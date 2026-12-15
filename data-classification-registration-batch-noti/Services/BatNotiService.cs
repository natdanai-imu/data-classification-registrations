using System.Diagnostics;
using System.Text.RegularExpressions;
using batch.Interfaces;
using batch.Models;
using batch.Models.Entities;
using batch.Config;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Polly;

using batch.Services.Templates;

namespace batch.Services;

public class BatNotiService
{
    private readonly IDestructionsRepository _repo;
    private readonly INotificationSender _notifier;
    private readonly IFailedNotificationRepository _failedRepo;
    private readonly NotiSettings _settings;
    private readonly MessagesOptions _messages;
    private readonly ILogger<BatNotiService> _logger;
    private readonly ResiliencePipeline _retryPipeline;
    private readonly DailyDigestTemplate _digestTemplate;
    private readonly BatchSummaryRenderer _renderer;
    private readonly TimeZoneInfo _thailandTz;
    private readonly IMongoDatabase _database;
    private readonly MongoDbSettings? _mongoSettings;
    private Dictionary<string, DeptNode>? _departmentMap;
    private readonly SemaphoreSlim _userMapLock = new(1, 1);
    private Dictionary<string, UserNode>? _userMapByUsername;
    private Dictionary<string, UserNode>? _userMapByFullName;
    private string _runId = "";
    private int _runSent;
    private int _runFailed;

    public BatNotiService(
        IDestructionsRepository repo,
        IFailedNotificationRepository failedRepo,
        INotificationSender notifier,
        IOptions<NotiSettings> settings,
        IOptions<MessagesOptions> messages,
        ILogger<BatNotiService> logger,
        DailyDigestTemplate digestTemplate,
        BatchSummaryRenderer renderer,
        IMongoDatabase database,
        IOptions<MongoDbSettings>? mongoSettings = null)
    {
        _repo = repo;
        _failedRepo = failedRepo;
        _notifier = notifier;
        _settings = settings.Value;
        _messages = messages.Value;
        _logger = logger;
        _digestTemplate = digestTemplate;
        _renderer = renderer;
        _database = database;
        _mongoSettings = mongoSettings?.Value;

        _thailandTz = GetTimeZone(_settings.TimeZoneId, _settings.WindowsTimeZoneId);

        _retryPipeline =
            new ResiliencePipelineBuilder()
                .AddRetry(new()
                {
                    MaxRetryAttempts = _settings.Polly.RetryCount,
                    Delay = TimeSpan.FromSeconds(
                        _settings.Polly.RetryDelaySeconds),
                    BackoffType =
                        Enum.Parse<DelayBackoffType>(
                            _settings.Polly.BackoffType,
                            ignoreCase: true),
                    UseJitter = _settings.Polly.UseJitter,
                    OnRetry = args =>
                    {
                        logger.LogWarning(
                            args.Outcome.Exception,
                            "{Msg}",
                            _messages.MongoRetry.Replace("{Attempt}", (args.AttemptNumber + 1).ToString())
                                .Replace("{Max}", _settings.Polly.RetryCount.ToString()));
                        return ValueTask.CompletedTask;
                    }
                })
                .Build();
    }

    private static TimeZoneInfo GetTimeZone(string timeZoneId, string windowsTimeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch
        {

            if (timeZoneId == "Asia/Bangkok")
                return OperatingSystem.IsWindows()
                    ? TimeZoneInfo.FindSystemTimeZoneById(windowsTimeZoneId)
                    : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            throw;
        }
    }

    private DateTime GetNow()
    {

        return DateTime.UtcNow;
    }

    private DateTime GetThaiNow()
    {

        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _thailandTz);
    }

    public async Task RunAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        _runId = GetThaiNow().AddYears(-543).ToString("yyyyMMdd-HHmmss");

        _logger.LogInformation("{Msg}", _messages.BatchStartedLog);
        _logger.LogInformation("{Msg}", _messages.BatchRunHeaderLog
            .Replace("{RunId}", _runId)
            .Replace("{GroupBy}", "Department"));

        try
        {
            var now = GetNow();
            var beforeExpireDays = _settings.BeforeExpireDays;

            // โหลดต้นไม้แผนกเพื่อไต่หา L1 (เฉพาะครั้งแรก)
            await EnsureDepartmentMapLoadedAsync(ct);

            // โหลดผู้ใช้เพื่อแมปหาอีเมล Maker (เฉพาะครั้งแรก)
            await EnsureUsersMapLoadedAsync(ct);

            var total = await _retryPipeline.ExecuteAsync(
                async token => await _repo.GetCountAsync(token), ct);

            if (!string.IsNullOrEmpty(_messages.DestructionsSummaryHeader))
                _logger.LogInformation("{Msg}", _messages.DestructionsSummaryHeader);

            if (total == 0)
            {
                _logger.LogInformation("{Msg}", _messages.NoRecords);
                return;
            }

            var expiredCount = await _retryPipeline.ExecuteAsync(
                async token => await _repo.GetExpiredCountAsync(now, token), ct);
            var expiringCount = await _retryPipeline.ExecuteAsync(
                async token => await _repo.GetExpiringCountAsync(
                    now, now.AddDays(beforeExpireDays), token), ct);

            _logger.LogInformation(
                "{Msg}",
                _messages.DestructionsSummary
                    .Replace("{Total:N0}", total.ToString("N0"))
                    .Replace("{Expired:N0}", expiredCount.ToString("N0"))
                    .Replace("{Days}", beforeExpireDays.ToString())
                    .Replace("{Expiring:N0}", expiringCount.ToString("N0"))
                    .Replace("{Valid:N0}", (total - expiredCount - expiringCount).ToString("N0")));


            await ProcessPendingNotificationsAsync(now, ct);

            sw.Stop();
            _logger.LogInformation(
                "{Msg}",
                _messages.BatchCompletedLog
                    .Replace("{RunId}", _runId)
                    .Replace("{Sent}", _runSent.ToString())
                    .Replace("{Failed}", _runFailed.ToString())
                    .Replace("{Duration}", (sw.ElapsedMilliseconds / 1000.0).ToString("0.000")));
            if (!string.IsNullOrEmpty(_messages.BatchDoneLog))
                _logger.LogInformation(
                    "{Msg}",
                    _messages.BatchDoneLog.Replace("{Ms}", sw.ElapsedMilliseconds.ToString()));
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("{Msg}", _messages.BatchCancelled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{Msg}", _messages.BatchFailed);
            throw;
        }
    }

    private async Task ProcessPendingNotificationsAsync(DateTime now, CancellationToken ct)
    {

        var pending = await _retryPipeline.ExecuteAsync(
            async token => await _repo.GetPendingNotificationsAsync(
                now, _settings.DestroyedStatuses, token), ct);

        // โน้ต: GetPendingNotificationsAsync กรองรายการที่ถูกทำลายแล้ว
        // (อยู่ใน deleted_destructions) ออกมาแล้ว — ถ้าต้องการนับจำนวนที่ถูก
        // กรองทิ้ง สามารถเพิ่มเมธอดนับต่างหากได้ (ปัจจุบันพิมพ์แค่ pending สุทธิ)
        if (pending.Count == 0)
        {
            _logger.LogInformation("{Msg}", _messages.NoPendingNoti);
            WriteSummaryBox(0, 0, 0, 0, 0, 0);
            return;
        }


        var maxAdvanceDays = _settings.BeforeExpireDays > 0 ? _settings.BeforeExpireDays : 30;
        var candidates = new List<(DataDestruction destruction, NotificationSchedule schedule)>();
        foreach (var destruction in pending)
        {
            // ป้องกันข้อมูลผิดปกติ: หากเป็นเอกสารที่ยังไม่หมดอายุ (ExpireDate > now)
            // แต่วันหมดอายุอยู่ไกลเกินช่วงเตือนล่วงหน้า (เช่น ยังเหลืออีกหลายปี) จะไม่ส่งแจ้งเตือน
            if (destruction.ExpireDate > now && destruction.ExpireDate > now.AddDays(maxAdvanceDays))
                continue;

            foreach (var schedule in destruction.NotificationSchedules)
            {
                if (schedule.IsSent || schedule.IsProcessing)
                    continue;
                // เฉพาะวันที่มาถึงแล้วหรือครบกำหนด
                if (schedule.NotificationDate > now)
                    continue;
                candidates.Add((destruction, schedule));
            }
        }

        var (pendingItems, conflictCount) = await ClaimCandidatesAsync(candidates, ct);

        if (pendingItems.Count == 0)
        {
            _logger.LogInformation(
                "{Msg}", _messages.AllClaimed.Replace("{Count}", conflictCount.ToString()));
            WriteSummaryBox(0, 0, 0, 0, conflictCount, 0);
            return;
        }


        var allItems = new List<(
            NotificationGroupItem item,
            ObjectId destructionId,
            DateTime notificationDate,
            List<string> recipientEmails,
            string recipientType,
            string? makerName,
            string? makerCode)>();

        foreach (var (destruction, schedule) in pendingItems)
        {
            var dept = ResolveDepartment(destruction);
            var (emails, type, mName, mCode) = ResolveRecipient(destruction, dept);

            allItems.Add((
                new NotificationGroupItem
                {
                    DocumentName = destruction.DocumentName,
                    Department = dept,
                    ExpireDate = destruction.ExpireDate,
                    NotificationDate = schedule.NotificationDate,
                    OffsetDays = schedule.OffsetDays,
                    DocumentType = destruction.DocumentType,
                    MakerName = destruction.MakerName,
                    MakerCode = destruction.MakerCode
                },
                destruction.Id,
                schedule.NotificationDate,
                emails,
                type,
                mName,
                mCode));
        }

        var groups = allItems
            .GroupBy(x => new
            {
                RecipientKey = x.recipientEmails.Count > 0 ? string.Join(";", x.recipientEmails.OrderBy(e => e)) : "",
                RecipientType = x.recipientType,
                Department = x.item.Department,
                MakerCode = x.recipientType == "Maker" ? x.makerCode ?? "" : "",
                MakerName = x.recipientType == "Maker" ? x.makerName ?? "" : ""
            })
            .ToList();

        _logger.LogInformation("{Msg}", _messages.PendingSummaryLog
            .Replace("{Items}", pendingItems.Count.ToString())
            .Replace("{Departments}", groups.Count.ToString()));

        var ui = new NotiProgressUi(_messages, _settings, pendingItems.Count, groups.Count);

        var thaiNow = GetThaiNow();

        var totalSent = 0;
        var totalFailed = 0;
        var totalGuarded = 0;

        var batch = new List<(
            NotificationGroupItem[] items,
            NotificationMessage message,
            List<(ObjectId destructionId, DateTime notificationDate)> ids,
            string displayName)>(groups.Count);

        foreach (var grp in groups)
        {
            ct.ThrowIfCancellationRequested();

            var deptName = string.IsNullOrWhiteSpace(grp.Key.Department)
                ? _messages.UnknownDepartment
                : grp.Key.Department;

            var targetName = grp.Key.RecipientType == "Maker"
                ? $"{deptName} (Maker: {grp.Key.MakerName ?? grp.Key.MakerCode})"
                : deptName;

            _logger.LogInformation(
                "{Msg}",
                _messages.SendingDepartment
                    .Replace("{Dept}", targetName)
                    .Replace("{Count}", grp.Count().ToString()));

            var groupItems = grp.Select(x => x.item).ToList();
            var groupEmails = grp.First().recipientEmails;

            if (_settings.GuardUnknownDepartment && groupEmails.Count == 0)
            {
                var guardedIds = grp
                    .Select(x => (x.destructionId, x.notificationDate))
                    .ToList();

                await _repo.BulkMarkAsSentAsync(
                    guardedIds
                        .Select(x => (x.destructionId, x.notificationDate, now))
                        .ToList(), ct);

                var dlqItems = guardedIds
                    .Select(x => new FailedNotification
                    {
                        DestructionId = x.destructionId,
                        NotificationDate = x.notificationDate,
                        ErrorMessage = grp.Key.RecipientType == "Maker"
                            ? "Maker email not found and department fallback unavailable"
                            : _messages.DlqUnknownDeptReason,
                        FailedAt = DateTime.UtcNow,
                        DocumentName = pendingItems
                            .FirstOrDefault(pi => pi.destruction.Id == x.destructionId)
                            .destruction?.DocumentName,
                        Department = deptName
                    })
                    .ToList();

                try
                {
                    await _failedRepo.AddRangeAsync(dlqItems, ct);
                }
                catch (Exception dlqEx)
                {
                    _logger.LogError(dlqEx,
                        "{Msg}",
                        _messages.DlqWriteFailed
                            .Replace("{Count}", dlqItems.Count.ToString()));
                }

                totalGuarded += guardedIds.Count;
                _logger.LogWarning(
                    "{Msg}",
                    _messages.DeptGuarded
                        .Replace("{Dept}", targetName)
                        .Replace("{Count}", guardedIds.Count.ToString()));

                ui.Advance(groupItems.Count, totalSent, totalFailed);
                continue;
            }

            var notiGroup = new NotificationGroup
            {
                Department = deptName,
                RecipientEmails = groupEmails,
                Items = groupItems,
                MakerName = grp.Key.RecipientType == "Maker" ? grp.Key.MakerName : null,
                MakerCode = grp.Key.RecipientType == "Maker" ? grp.Key.MakerCode : null,
                MakerEmail = grp.Key.RecipientType == "Maker" && groupEmails.Count > 0 ? groupEmails[0] : null,
                RecipientType = grp.Key.RecipientType
            };

            var message = new NotificationMessage
            {
                To = groupEmails.Count > 0 ? groupEmails[0] : "",
                Recipients = groupEmails,
                Subject = _digestTemplate.BuildSubject(notiGroup),
                Body = _digestTemplate.BuildTextBody(notiGroup, thaiNow),
                HtmlBody = _digestTemplate.BuildHtmlBody(notiGroup, thaiNow),
                Metadata = new Dictionary<string, object>
                {
                    [_messages.MetadataTypeKey] = _messages.MetadataType,
                    [_messages.MetadataDepartmentKey] = deptName,
                    ["recipientType"] = grp.Key.RecipientType,
                    ["makerName"] = grp.Key.MakerName ?? "",
                    ["makerCode"] = grp.Key.MakerCode ?? "",
                    [_messages.MetadataItemCountKey] = groupItems.Count,
                    [_messages.MetadataOverdueCountKey] = groupItems.Count(x => x.OffsetDays > 0),
                    [_messages.MetadataTodayCountKey] = groupItems.Count(x => x.OffsetDays == 0),
                    [_messages.MetadataUpcomingCountKey] = groupItems.Count(x => x.OffsetDays < 0)
                }
            };

            var deptDestructionIds = grp
                .Select(x => (x.destructionId, x.notificationDate))
                .ToList();

            batch.Add((groupItems.ToArray(), message, deptDestructionIds, targetName));
        }

        var messages = batch.Select(b => b.message).ToList();

        foreach (var msg in messages)
        {
            _logger.LogInformation(
                "EMAIL DEBUG | To={To} | Recipients={Recipients} | Subject={Subject} | Department={Department} | Maker={Maker} | BodyLength={BodyLength} | HtmlBodyLength={HtmlBodyLength}",
                msg.To,
                string.Join(",", msg.Recipients ?? []),
                msg.Subject,
                msg.Metadata?.GetValueOrDefault(_messages.MetadataDepartmentKey)?.ToString(),
                msg.Metadata?.GetValueOrDefault("makerName")?.ToString(),
                msg.Body?.Length ?? 0,
                msg.HtmlBody?.Length ?? 0);
        }

        var results = await _notifier.SendBatchAsync(messages, ct);
        var progressLoggedSec = -1L;

        for (var i = 0; i < batch.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            var (groupItems, _, deptDestructionIds, targetName) = batch[i];
            var result = results[i];

            if (result.Success)
            {
                await _repo.BulkMarkAsSentAsync(
                    deptDestructionIds
                        .Select(x => (x.destructionId, x.notificationDate, now))
                        .ToList(), ct);
                totalSent += deptDestructionIds.Count;
                _logger.LogInformation(
                    "{Msg}",
                    _messages.DeptSent
                        .Replace("{Dept}", targetName)
                        .Replace("{Count}", deptDestructionIds.Count.ToString()));
            }
            else
            {
                await _repo.BulkRevertProcessingAsync(deptDestructionIds, ct);
                totalFailed += deptDestructionIds.Count;
                _logger.LogWarning(
                    "{Msg}",
                    _messages.DeptFailed
                        .Replace("{Dept}", targetName)
                        .Replace("{Count}", deptDestructionIds.Count.ToString())
                        .Replace("{Error}", result.Error ?? ""));

                var dlqItems = deptDestructionIds
                    .Select(x => new FailedNotification
                    {
                        DestructionId = x.destructionId,
                        NotificationDate = x.notificationDate,
                        ErrorMessage = result.Error ?? _messages.DlqErrorMessage,
                        FailedAt = DateTime.UtcNow,
                        DocumentName = pendingItems
                            .FirstOrDefault(pi => pi.destruction.Id == x.destructionId)
                            .destruction?.DocumentName,
                        Department = targetName
                    })
                    .ToList();

                try
                {
                    await _failedRepo.AddRangeAsync(dlqItems, ct);
                }
                catch (Exception dlqEx)
                {
                    _logger.LogError(dlqEx,
                        "{Msg}",
                        _messages.DlqWriteFailed
                            .Replace("{Count}", dlqItems.Count.ToString()));
                }
            }

            ui.Advance(groupItems.Length, totalSent, totalFailed);


            var elapsedSec = ui.ElapsedMilliseconds / 1000;
            if (elapsedSec >= 0 && progressLoggedSec < 0 ||
                elapsedSec - progressLoggedSec >= _settings.ProgressLogIntervalMs / 1000)
            {
                progressLoggedSec = elapsedSec;
                _logger.LogInformation(
                    "{Msg}",
                    _messages.ProgressLog
                        .Replace("{Done}", (i + 1).ToString())
                        .Replace("{Total}", batch.Count.ToString())
                        .Replace("{Percent:0.0}", $"{((i + 1) * 100.0 / batch.Count):0.0}")
                        .Replace("{Sent}", totalSent.ToString())
                        .Replace("{Failed}", totalFailed.ToString()));
            }
        }

        ui.ClearLine();

        WriteSummaryBox(
            groups.Count,
            totalSent,
            totalFailed,
            totalGuarded,
            conflictCount,
            ui.ElapsedMilliseconds);

        if (!string.IsNullOrEmpty(_messages.BatchSummaryLog))
            _logger.LogInformation(
                "{Msg}",
                _messages.BatchSummaryLog
                    .Replace("{DeptCount}", groups.Count.ToString())
                    .Replace("{Sent}", totalSent.ToString())
                    .Replace("{Failed}", totalFailed.ToString())
                    .Replace("{Guarded}", totalGuarded.ToString())
                    .Replace("{Conflicts}", conflictCount.ToString()));

        _runSent = totalSent;
        _runFailed = totalFailed;
    }








    private void WriteSummaryBox(int deptGroups, int sent, int failed, int guarded, int conflicts, long durationMs)
    {
        var durationSec = durationMs / 1000.0;
        var values = new Dictionary<string, string>
        {
            ["DurationMs"] = durationMs.ToString("N0"),
            ["DurationSec"] = $"{durationSec:0.0}",
            ["DeptGroups"] = deptGroups.ToString("N0"),
            ["Sent"] = sent.ToString("N0"),
            ["Failed"] = failed.ToString("N0"),
            ["Guarded"] = guarded.ToString("N0"),
            ["Conflicts"] = conflicts.ToString("N0")
        };

        _renderer.Render(failed == 0 && guarded == 0, values);
    }

    private string ResolveDepartment(DataDestruction destruction)
    {
        // ไต่ต้นไม้แผนกหา L1 (เหมือน batch-expire) เพื่อจับคู่กับ DepartmentRecipients
        if (!string.IsNullOrWhiteSpace(destruction.Department))
            return ResolveL1(destruction.Department);

        var makerCode = destruction.MakerCode;
        if (string.IsNullOrWhiteSpace(makerCode))
            return string.Empty;

        var match = Regex.Match(makerCode, @"^[A-Za-z0-9]+");
        if (!match.Success)
            return string.Empty;

        return _settings.MakerCodePrefixDepartments.TryGetValue(match.Value, out var dept)
            ? dept
            : string.Empty;
    }

    private string ResolveL1(string department)
    {
        if (string.IsNullOrWhiteSpace(department))
            return department;

        if (_departmentMap is null)
            return department.Trim();

        var current = department.Trim();
        var safety = 10;

        while (!string.IsNullOrEmpty(current) && safety-- > 0)
        {
            if (!_departmentMap.TryGetValue(current, out var node))
                break;

            if (string.Equals(node.Level, "L1", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(node.Head))
            {
                return node.Code;
            }

            current = node.Head;
        }

        return department.Trim();
    }

    private sealed class DeptNode
    {
        public string Code { get; set; } = string.Empty;
        public string Level { get; set; } = string.Empty;
        public string Head { get; set; } = string.Empty;
    }

    private async Task EnsureDepartmentMapLoadedAsync(CancellationToken ct)
    {
        if (_departmentMap is not null)
            return;

        try
        {
            var collName = "department_level";
            var coll = _database.GetCollection<BsonDocument>(collName);
            var docs = await coll.Find(FilterDefinition<BsonDocument>.Empty)
                .ToListAsync(ct);

            var map = new Dictionary<string, DeptNode>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in docs)
            {
                var code = d.GetValue("code", "").AsString;
                if (string.IsNullOrWhiteSpace(code))
                    continue;
                map[code] = new DeptNode
                {
                    Code = code,
                    Level = d.GetValue("level", "").AsString,
                    Head = d.GetValue("headCode", "").AsString
                };
            }

            _departmentMap = map;
            _logger.LogInformation(
                "Loaded {Count} department nodes (L1 resolution) from {Coll}",
                map.Count, collName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex, "Failed to load department_level map — L1 resolution disabled");
            _departmentMap = null;
        }
    }

    private sealed class UserNode
    {
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DepartmentCode { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    private async Task EnsureUsersMapLoadedAsync(CancellationToken ct)
    {
        if (_userMapByUsername is not null)
            return;

        if (_database is null)
            return;

        await _userMapLock.WaitAsync(ct);
        try
        {
            if (_userMapByUsername is not null)
                return;

            var byUsername = new Dictionary<string, UserNode>(StringComparer.OrdinalIgnoreCase);
            var byFullName = new Dictionary<string, UserNode>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var collName = !string.IsNullOrWhiteSpace(_mongoSettings?.CollectionNames?.Users)
                    ? _mongoSettings.CollectionNames.Users
                    : "users";

                var coll = _database.GetCollection<BsonDocument>(collName);
                var docs = await coll.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync(ct);

                foreach (var d in docs)
                {
                    var username = d.Contains("username") && !d["username"].IsBsonNull ? d["username"].AsString : "";
                    var email = d.Contains("email") && !d["email"].IsBsonNull ? d["email"].AsString : "";
                    var fullName = d.Contains("fullName") && !d["fullName"].IsBsonNull ? d["fullName"].AsString : "";
                    var dept = d.Contains("departmentCode") && !d["departmentCode"].IsBsonNull ? d["departmentCode"].AsString : "";
                    var isActive = !d.Contains("isActive") || d["isActive"].IsBsonNull || d["isActive"].AsBoolean;

                    if (string.IsNullOrWhiteSpace(email))
                        continue;

                    var node = new UserNode
                    {
                        Username = username,
                        FullName = fullName,
                        Email = email.Trim(),
                        DepartmentCode = dept,
                        IsActive = isActive
                    };

                    if (!string.IsNullOrWhiteSpace(username) && !byUsername.ContainsKey(username.Trim()))
                        byUsername[username.Trim()] = node;

                    if (!string.IsNullOrWhiteSpace(fullName) && !byFullName.ContainsKey(fullName.Trim()))
                        byFullName[fullName.Trim()] = node;
                }

                _userMapByUsername = byUsername;
                _userMapByFullName = byFullName;
                _logger.LogInformation(
                    "Loaded {Count} active users into user lookup map from {Coll}",
                    byUsername.Count, collName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex, "Failed to load users collection — Maker email resolution will fallback to department");
                _userMapByUsername = byUsername;
                _userMapByFullName = byFullName;
            }
        }
        finally
        {
            _userMapLock.Release();
        }
    }

    private (List<string> emails, string recipientType, string? makerName, string? makerCode) ResolveRecipient(
        DataDestruction destruction,
        string deptName)
    {
        if (_settings.EnableMakerNotification)
        {
            var makerCode = destruction.MakerCode?.Trim();
            var makerName = destruction.MakerName?.Trim();

            // 1. ค้นหาจาก makerCode ตรงกับ username
            if (!string.IsNullOrWhiteSpace(makerCode) &&
                _userMapByUsername != null &&
                _userMapByUsername.TryGetValue(makerCode, out var userByCode) &&
                userByCode.IsActive &&
                !string.IsNullOrWhiteSpace(userByCode.Email))
            {
                return ([userByCode.Email], "Maker", !string.IsNullOrWhiteSpace(userByCode.FullName) ? userByCode.FullName : makerName, makerCode);
            }

            // 2. ค้นหาจาก makerName ตรงกับ fullName
            if (!string.IsNullOrWhiteSpace(makerName) &&
                _userMapByFullName != null &&
                _userMapByFullName.TryGetValue(makerName, out var userByName) &&
                userByName.IsActive &&
                !string.IsNullOrWhiteSpace(userByName.Email))
            {
                return ([userByName.Email], "Maker", userByName.FullName, !string.IsNullOrWhiteSpace(userByName.Username) ? userByName.Username : makerCode);
            }
        }

        // 3. Fallback: ถ้าเปิด FallbackToDepartmentIfMakerNotFound ให้ส่งเข้า DepartmentRecipients
        if (_settings.FallbackToDepartmentIfMakerNotFound)
        {
            if (_settings.DepartmentRecipients.TryGetValue(deptName, out var deptEmails) && deptEmails.Count > 0)
            {
                return (deptEmails, "Department", null, null);
            }
        }

        return ([], "Unknown", destruction.MakerName, destruction.MakerCode);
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
            template = System.Text.RegularExpressions.Regex.Replace(
                template,
                $@"\{{{pair.Key}:[^}}]*\}}",
                pair.Value);
        }

        return template;
    }


    private sealed class NotiProgressUi
    {
        private readonly NotiUiMessages _ui;
        private readonly int _totalItems;
        private readonly int _totalDepts;
        private readonly int _barWidth;
        private readonly char[] _spinner;
        private readonly bool _enabled;
        private readonly bool _fallback;
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        private readonly int _renderIntervalMs;

        private int _spinnerIndex;
        private int _processed;
        private int _deptIndex;
        private int _sent;
        private int _failed;
        private long _lastRenderMs;
        private int _lastLineLength;

        public long ElapsedMilliseconds => _sw.ElapsedMilliseconds;

        public NotiProgressUi(MessagesOptions messages, NotiSettings settings, int totalItems, int totalDepts)
        {
            _ui = messages.Ui;
            _totalItems = Math.Max(1, totalItems);
            _totalDepts = Math.Max(1, totalDepts);
            _spinner = _ui.SpinnerChars.ToCharArray();
            _renderIntervalMs = Math.Max(_ui.RenderIntervalMinMs, settings.ProgressRenderIntervalMs);

            var uiWanted = settings.EnableConsoleUI;
            try
            {
                _fallback = Console.IsOutputRedirected;
                _enabled = uiWanted && !_fallback;
            }
            catch
            {
                _fallback = true;
                _enabled = false;
            }

            var width = Math.Max(_ui.BarMinWidth, settings.ProgressBarWidth);
            try
            {
                width = Math.Max(
                    _ui.BarClampMaxWidth,
                    Math.Min(Console.WindowWidth - _ui.BarWindowMarginChars, width));
            }
            catch
            {
                width = _ui.BarFallbackWidth;
            }

            _barWidth = Math.Max(_ui.BarMinWidth, width);
        }

        public void Advance(int processedDelta, int sent, int failed)
        {
            _processed += processedDelta;
            _deptIndex++;
            _sent = sent;
            _failed = failed;

            var nowMs = _sw.ElapsedMilliseconds;
            if (nowMs - _lastRenderMs < _renderIntervalMs)
                return;

            _lastRenderMs = nowMs;
            Render();
        }

        public void ClearLine()
        {
            if (!_enabled)
                return;

            try
            {
                Console.Write($"\r{new string(' ', Math.Max(0, _lastLineLength))}\r");
                _lastLineLength = 0;
            }
            catch
            {
            }
        }

        private void Render()
        {
            var percent = Math.Min(1.0, (double)_processed / _totalItems);
            var elapsed = _sw.Elapsed.TotalSeconds;
            var spinnerChar = _spinner[(_spinnerIndex++) % _spinner.Length];

            var values = new Dictionary<string, string>
            {
                ["Spinner"] = spinnerChar.ToString(),
                ["Title"] = _ui.ProgressTitle,
                ["DeptIndex"] = _deptIndex.ToString(),
                ["DeptTotal"] = _totalDepts.ToString("N0"),
                ["Percent"] = $"{percent * 100:0.0}",
                ["Sent"] = _sent.ToString("N0"),
                ["Failed"] = _failed.ToString("N0"),
                ["Elapsed"] = $"{elapsed:0.0}"
            };

            if (_fallback || !_enabled)
            {
                var line = FormatTemplate(_ui.ProgressFallbackTemplate, values);
                try
                {
                    Console.WriteLine(line);
                }
                catch
                {
                }

                return;
            }

            var filled = (int)Math.Round(percent * _barWidth);
            var filledChar = _ui.BarFilledChar[0];
            var emptyChar = _ui.BarEmptyChar[0];
            values["Bar"] =
                new string(filledChar, Math.Max(0, filled)) +
                new string(emptyChar, Math.Max(0, _barWidth - filled));

            var rendered = FormatTemplate(_ui.ProgressLineTemplate, values);

            try
            {
                if (rendered.Length < _lastLineLength)
                {
                    rendered = rendered.PadRight(_lastLineLength);
                }

                _lastLineLength = rendered.Length;
                Console.Write($"\r{rendered}");
            }
            catch
            {
            }
        }
    }

    private async Task<(List<(DataDestruction destruction, NotificationSchedule schedule)> claimed, int conflicts)>
        ClaimCandidatesAsync(
            List<(DataDestruction destruction, NotificationSchedule schedule)> candidates,
            CancellationToken ct)
    {
        var claimed = new List<(DataDestruction destruction, NotificationSchedule schedule)>(candidates.Count);
        var conflicts = 0;

        for (var offset = 0; offset < candidates.Count; offset += _settings.ClaimConcurrency)
        {
            var batch = candidates.Skip(offset).Take(_settings.ClaimConcurrency).ToList();
            var tasks = batch
                .Select(c => _repo.MarkScheduleAsProcessingAsync(
                    c.destruction.Id, c.schedule.NotificationDate, ct))
                .ToList();

            var results = await Task.WhenAll(tasks);

            for (var i = 0; i < results.Length; i++)
            {
                if (results[i])
                    claimed.Add((batch[i].destruction, batch[i].schedule));
                else
                    conflicts++;
            }
        }

        return (claimed, conflicts);
    }
}
