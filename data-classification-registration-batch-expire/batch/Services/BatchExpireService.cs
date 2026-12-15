using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;
using batch.Interfaces;
using batch.Models.Entities;

using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Polly;

namespace batch.Services;

public class BatchExpireService : IBatchExpireService
{
    private readonly IDataRegistrationRepository _regRepo;
    private readonly IDataDestructionRepository _desRepo;
    private readonly ILogger<BatchExpireService> _logger;
    private readonly BatchSettings _batchSettings;
    private readonly ExpireCalculator _expireCalculator;
    private readonly ResiliencePipeline _retryPipeline;
    private readonly IMongoClient _mongoClient;
    private readonly MongoDbSettings _mongoSettings;

    // L1 cache (โหลดครั้งเดียว แทน N+1 query)
    private Dictionary<string, DeptNode>? _departmentMap;
    private readonly SemaphoreSlim _mapLock = new(1, 1);

    // ปรับแต่งความเร็ว (โหลดจาก config ถ้ามี)
    private int ParallelConsumers =>
        Math.Max(1, _batchSettings.ParallelInsertConsumers);
    private int InsertChunkSize =>
        Math.Max(100, _batchSettings.ParallelInsertChunkSize);
    private int ProducerBuffer =>
        Math.Max(InsertChunkSize, _batchSettings.ParallelInsertBuffer);

    public BatchExpireService(
        IDataRegistrationRepository regRepo,
        IDataDestructionRepository desRepo,
        ILogger<BatchExpireService> logger,
        IOptionsMonitor<BatchSettings> batchSettings,
        ExpireCalculator expireCalculator,
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> mongoSettings)
    {
        _regRepo = regRepo;
        _desRepo = desRepo;
        _logger = logger;
        _batchSettings = batchSettings.CurrentValue;
        _expireCalculator = expireCalculator;

        _retryPipeline =
            new ResiliencePipelineBuilder()
                .AddRetry(new()
                {
                    MaxRetryAttempts =
                        _batchSettings.RetryCount,

                    Delay =
                        TimeSpan.FromSeconds(
                            _batchSettings.RetryDelaySeconds),

                    BackoffType =
                        Enum.Parse<DelayBackoffType>(
                            _batchSettings.Polly.BackoffType,
                            ignoreCase: true),

                    UseJitter = _batchSettings.Polly.UseJitter,

                    OnRetry = args =>
                    {
                        _logger.LogWarning(
                            args.Outcome.Exception,
                            _batchSettings.Messages.MongoRetry,
                            args.AttemptNumber + 1,
                            _batchSettings.RetryCount);

                        return ValueTask.CompletedTask;
                    }
                })
                .Build();

        _mongoClient = mongoClient;
        _mongoSettings = mongoSettings.Value;
    }

    public async Task ProcessExpireAsync(
        CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var now = DateTime.UtcNow;
        var summary = new BatchSummary();

        try
        {
            // ===== SETUP แบบขนาน: อัปเดตสถานะ + โหลดแผนก พร้อมกัน =====
            var statusTask = UpdateDestructionStatusesAsync(now, summary, ct);
            var mapTask = EnsureDepartmentMapLoadedAsync(ct);
            await Task.WhenAll(statusTask, mapTask);

            var totalEligible =
                await _retryPipeline.ExecuteAsync(
                    async token =>
                        await _regRepo.GetValidApprovedCountAsync(token),
                    ct);

            if (totalEligible == 0)
            {
                _logger.LogInformation(
                    _batchSettings.Messages.NoEligibleRegistrations);
                return;
            }

            // ===== PIPELINE: producer(อ่าน) -> Channel -> consumers(insert ขนาน) =====
            var channel = Channel.CreateBounded<DataDestruction>(
                new BoundedChannelOptions(ProducerBuffer)
                {
                    SingleReader = false,
                    SingleWriter = true,
                    FullMode = BoundedChannelFullMode.Wait
                });

            var counters = new BatchCounters();
            var consumers = new List<Task>(ParallelConsumers);
            var completionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            for (var i = 0; i < ParallelConsumers; i++)
            {
                consumers.Add(RunConsumerAsync(
                    channel.Reader,
                    now,
                    summary,
                    counters,
                    completionCts.Token));
            }

            // ===== PRODUCER: สตรีม registration -> create -> ลง channel =====
            var prodSw = Stopwatch.StartNew();

            await foreach (var registration in _regRepo
                .StreamValidApprovedRegistrationsAsync(ct))
            {
                var destruction = CreateDestruction(registration, now);
                await channel.Writer.WriteAsync(destruction, ct);
            }

            channel.Writer.Complete();
            prodSw.Stop();

            // รอ consumer ทั้งหมดเสร็จ
            await Task.WhenAll(consumers);

            sw.Stop();

            summary.Created = counters.Created;
            summary.ExistingSkipped = counters.Rejected;

            var durationMs = sw.ElapsedMilliseconds;
            var durationSec = sw.Elapsed.TotalSeconds;
            var totalScanned = totalEligible;
            var alreadyPresent = counters.Rejected;
            var createdDocs = counters.Created;

            _logger.LogInformation(
                _batchSettings.Messages.BatchCompleted,
                counters.Processed,
                summary.Created,
                summary.ExistingSkipped,
                durationMs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, _batchSettings.Messages.BatchExpireFailed);
            throw;
        }
    }

    // ===== CONSUMER: อ่านจาก channel เป็น chunk แล้ว BulkInsertSafeAsync =====
    private async Task RunConsumerAsync(
        ChannelReader<DataDestruction> reader,
        DateTime now,
        BatchSummary summary,
        BatchCounters counters,
        CancellationToken ct)
    {
        var chunk = new List<DataDestruction>(InsertChunkSize);

        try
        {
            await foreach (var item in reader.ReadAllAsync(ct))
            {
                chunk.Add(item);
                Interlocked.Increment(ref counters.Processed);

                if (chunk.Count < InsertChunkSize)
                    continue;

                await FlushChunkAsync(
                    chunk,
                    counters,
                    ct);

                chunk.Clear();
            }

            // flush ที่เหลือ
            if (chunk.Count > 0)
            {
                await FlushChunkAsync(
                    chunk,
                    counters,
                    ct);
                chunk.Clear();
            }
        }
        catch (OperationCanceledException)
        {
            // ยกเลิกตามปกติ
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref counters.Errors);
            _logger.LogWarning(ex, _batchSettings.Messages.BulkInsertChunkFailed);
        }
    }

    private async Task FlushChunkAsync(
        List<DataDestruction> chunk,
        BatchCounters counters,
        CancellationToken ct)
    {
        try
        {
            var rejected =
                await _desRepo.BulkInsertSafeAsync(chunk, ct);

            Interlocked.Add(ref counters.Created, chunk.Count - rejected);
            Interlocked.Add(ref counters.Rejected, rejected);
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref counters.Errors);
            _logger.LogWarning(ex, _batchSettings.Messages.BulkInsertChunkFailed);
        }
    }

    /// <summary>
    /// ตัวนับแบบ thread-safe สำหรับ consumer หลายตัวที่ทำงานขนาน
    /// </summary>
    private sealed class BatchCounters
    {
        public int Processed;
        public int Created;
        public int Rejected;
        public int Errors;
    }

    private static string FormatTemplate(
        string template,
        IReadOnlyDictionary<string, string> values)
    {
        if (string.IsNullOrEmpty(template) || values is null)
            return template;

        foreach (var pair in values)
        {
            template = template.Replace(
                $"{{{pair.Key}}}",
                pair.Value);
        }

        return template;
    }

    private async Task UpdateDestructionStatusesAsync(
        DateTime now,
        BatchSummary summary,
        CancellationToken ct)
    {
        var defaultStatus = _batchSettings.DestructionStatus;
        var expiredStatus = _batchSettings.ExpiredStatus;
        var overdueStatus = _batchSettings.OverdueStatus;
        var overdueDays =
            _batchSettings.NotificationSettings.OverdueExpireDays;

        var expiredCount =
            await _retryPipeline.ExecuteAsync(
                async token =>
                    await _desRepo
                        .UpdateStatusByExpireDateAsync(
                            defaultStatus,
                            expiredStatus,
                            "DS05",
                            now,
                            token),
                ct);

        var overdueCount =
            await _retryPipeline.ExecuteAsync(
                async token =>
                    await _desRepo
                        .UpdateStatusByExpireDateAsync(
                            expiredStatus,
                            overdueStatus,
                            "DS05",
                            now.AddDays(-overdueDays),
                            token),
                ct);

        summary.Expired = (int)expiredCount;
        summary.Overdue = (int)overdueCount;

        if (expiredCount > 0 || overdueCount > 0)
        {
            _logger.LogDebug(
                _batchSettings.Messages.DestructionStatusTransition,
                expiredCount,
                overdueCount);
        }
    }

    private DataDestruction CreateDestruction(
        DataRegistration item,
        DateTime now)
    {
        var expireDate =
            _expireCalculator.Calculate(
                item.DocumentDate,
                item.RetentionPeriodHardCopy,
                item.RetentionPeriodElectronic,
                item.DestructionPeriodHardMonths,
                item.DestructionPeriodElecMonths);

        return new DataDestruction
        {
            RegistrationId = item.Id,

            ExpireDate = expireDate,

            CreatedAt = now,
            UpdatedAt = now,

            Status = _batchSettings.DestructionStatus,

            ValidateStatus = null,

            NotificationSchedules = BuildSchedule(expireDate),

            DocumentName = item.DocumentName,
            Department = item.Department,
            LineManager = ResolveL1(item.Department),
            MakerCode = item.MakerCode,
            MakerName = item.MakerName,
            DocumentType = item.DocumentType,
            RopaId = item.RopaId,
            DestructionPeriodHardMonths = item.DestructionPeriodHardMonths,
            DestructionPeriodElecMonths = item.DestructionPeriodElecMonths
        };
    }

    private sealed class DeptNode
    {
        public string Code { get; set; } = "";
        public string Level { get; set; } = "";
        public string Head { get; set; } = "";
    }


    private async Task EnsureDepartmentMapLoadedAsync(
        CancellationToken ct)
    {
        if (_departmentMap is not null)
            return;

        await _mapLock.WaitAsync(ct);
        try
        {
            if (_departmentMap is not null)
                return;

            var map = new Dictionary<string, DeptNode>(
                StringComparer.OrdinalIgnoreCase);

            try
            {
                var coll = _mongoClient
                    .GetDatabase(_mongoSettings.DatabaseName)
                    .GetCollection<BsonDocument>("department_level");

                using var cursor = await coll.FindAsync(
                    Builders<BsonDocument>.Filter.Empty,
                    cancellationToken: ct);

                while (await cursor.MoveNextAsync(ct))
                {
                    foreach (var d in cursor.Current)
                    {
                        var code = d.Contains("code")
                            ? d["code"].AsString
                            : "";
                        if (string.IsNullOrWhiteSpace(code))
                            continue;

                        map[code] = new DeptNode
                        {
                            Code = code,
                            Level = d.Contains("level")
                                ? d["level"].AsString
                                : "",
                            Head = d.Contains("headCode")
                                ? d["headCode"].AsString
                                : (d.Contains("parentCode")
                                    ? d["parentCode"].AsString
                                    : "")
                        };
                    }
                }

                _logger.LogInformation(
                    "Loaded {Count} department nodes into L1 cache",
                    map.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "โหลด department_level ไม่สำเร็จ (lineManager จะว่างสำหรับรายการที่ไม่มี)");
            }

            _departmentMap = map;
        }
        finally
        {
            _mapLock.Release();
        }
    }
    
    private string? ResolveL1(string? department)
    {
        if (string.IsNullOrWhiteSpace(department))
            return null;

        if (_departmentMap is null)
            return department.Trim();

        var current = department.Trim();
        var safety = 10;

        while (!string.IsNullOrEmpty(current) && safety-- > 0)
        {
            if (!_departmentMap.TryGetValue(current, out var node))
                break;

            if (string.Equals(
                    node.Level,
                    "L1",
                    StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(node.Head))
            {
                return node.Code;
            }

            current = node.Head;
        }

        // ไม่เจอ L1 ชัดเจน (รหัสแผนกไม่อยู่ใน tree) → ใช้แผนกตั้งต้นเป็น fallback
        return department.Trim();
    }

    private List<NotificationSchedule> BuildSchedule(
        DateTime expireDate)
    {
        var offsets =
            _batchSettings.NotificationSettings.NotificationOffsets;

        var result = offsets
            .Distinct()
            .Select(offset =>
            {
                // หากระบุเป็นเลขบวก (เช่น 30, 14, 7) ให้นำมาลบออกจากวันหมดอายุโดยตรงตามคำแนะนำ
                // หากระบุเป็นเลขติดลบ (-30, -14, -7) ก็นำมาลบตามเดิม
                var daysToSubtract = Math.Abs(offset);
                var notiDate = expireDate.AddDays(-daysToSubtract);
                var storedOffset = -daysToSubtract;
                return CreateSchedule(notiDate, storedOffset);
            })
            .ToList();

        return result
            .OrderBy(x => x.NotificationDate)
            .ToList();
    }

    private static NotificationSchedule CreateSchedule(
        DateTime date,
        int offset)
    {
        return new NotificationSchedule
        {
            NotificationDate = date,
            OffsetDays = offset
        };
    }
}
