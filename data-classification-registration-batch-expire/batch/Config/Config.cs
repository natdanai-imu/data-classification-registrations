using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Quartz;
using Microsoft.Extensions.Options;
using batch.Config;

namespace batch.Config;

public class BatchSettings
{
    [Required]
    [MinLength(1)]
    public string CronExpression { get; set; } = default!;

    [Required]
    [MinLength(1)]
    public string ApprovedStatus { get; set; } = default!;

    [Range(0, 10)]
    public int RetryCount { get; set; }

    [Required]
    public NotificationSettings NotificationSettings { get; set; } = new();

    [Range(1, 60)]
    public int RetryDelaySeconds { get; set; }

    [Required]
    [MinLength(1)]
    public string DestructionStatus { get; set; } = default!;

    [Required]
    [MinLength(1)]
    public string ExpiredStatus { get; set; } = default!;

    [Required]
    [MinLength(1)]
    public string OverdueStatus { get; set; } = default!;

    [Required]
    public QuartzSettings Quartz { get; set; } = new();

    [Required]
    public PollySettings Polly { get; set; } = new();

    [Required]
    public AppSettings App { get; set; } = new();


    [Range(1, 20000)]
    public int BatchInsertSize { get; set; } = 5000;

    // ===== ความเร็วสูงสุด (parallel producer/consumer) =====
    [Range(1, 64)]
    public int ParallelInsertConsumers { get; set; } = 8;

    [Range(100, 50000)]
    public int ParallelInsertChunkSize { get; set; } = 2000;

    [Range(100, 200000)]
    public int ParallelInsertBuffer { get; set; } = 20000;

    public MessagesOptions Messages { get; set; } = new();
    public ErrorMessagesOptions ErrorMessages { get; set; } = new();
}


public class MessagesOptions
{
    public string JobStarted { get; set; } = "Job Started\nJobKey={JobKey}\nTriggerKey={TriggerKey}\nScheduledFireTime={ScheduledFireTime}\nFireTime={FireTime}";
    public string JobCompleted { get; set; } = "Job Completed\nJobKey={JobKey}\nDurationMs={Duration}";
    public string JobFailed { get; set; } = "Job Failed\nJobKey={JobKey}\nDurationMs={Duration}";
    public string BatchCompleted { get; set; } =
        "Batch completed: Processed={Processed} Created={Created} Skipped={Skipped} DurationMs={DurationMs}";
    public string DestructionStatusTransition { get; set; } =
        "Destruction status transition: Pending→Expired={Expired} Expired→Overdue={Overdue}";
    public string NoEligibleRegistrations { get; set; } = "No approved/eligible registrations to process";
    public string BulkInsertChunkFailed { get; set; } = "Bulk insert chunk failed — continuing";
    public string BatchExpireFailed { get; set; } = "BatchExpire Failed";
    public string MongoRetry { get; set; } = "Mongo retry {Attempt}/{Max}";
    public string IndexInitSuccess { get; set; } = "Mongo indexes initialized successfully";
    public string IndexInitFailed { get; set; } = "Mongo index initialization failed";
    public string IndexCreating { get; set; } = "Creating index {IndexName} on {Collection}";
    public string IndexSkipping { get; set; } = "Skipping index {IndexName} (name exists: {NameHit}, key pattern exists: {FpHit}, unique match: {UniqueHit})";
    public string ConfigReloaded { get; set; } = "Runtime config reloaded from Mongo (version {Version}).";
    public string ConfigVersionUnchanged { get; set; } = "Runtime config version unchanged ({Version}).";
    public string ConfigDocMissing { get; set; } = "Runtime config doc missing in Mongo — keeping current config.";
    public string ConfigReadFailed { get; set; } = "Runtime config read from Mongo failed: {Message} — keeping current config.";
    public string ConfigValidationFailed { get; set; } = "Runtime config validation failed: {Errors} — keeping current config.";
    public string InvalidCron { get; set; } = "Runtime config has an invalid Quartz cron '{Cron}'; keeping existing schedule.";
    public string TriggerNotReady { get; set; } = "Trigger '{Key}' not ready yet (scheduler starting?) — skip this poll.";
    public string TriggerRescheduled { get; set; } = "Quartz trigger '{Key}' rescheduled from '{Old}' to '{New}'.";
    public string CronRescheduleFailed { get; set; } = "Cron reschedule check failed (จะลองใหม่รอบถัดไป)";
    public string ConfigPollFailed { get; set; } = "Runtime config poll from Mongo failed";
}

public class ErrorMessagesOptions
{
    public string DocumentDateRequired { get; set; } = "DocumentDate is required";
    public string RetentionMustBePositive { get; set; } = "RetentionPeriod must be greater than zero";
    public string BatchExpireTerminated { get; set; } = "batch-expire terminated unexpectedly";
    public string MongoPingOk { get; set; } = "MongoDB ping OK";
    public string MongoPingNonOk { get; set; } = "MongoDB ping returned non-ok";
    public string MongoPingFailed { get; set; } = "MongoDB ping failed: {ErrorMessage}";
    public string ConfigUnavailableFatal { get; set; } = "Cannot start: runtime config unavailable in Mongo ({Status}: {Message}). Insert batchexpireconfig/BatchSettings first (see README).";
}


public class QuartzSettings
{
    [Required]
    [MinLength(1)]
    public string TriggerIdentity { get; set; } = "BatchExpireTrigger";

    public bool WaitForJobsToComplete { get; set; } = true;
}

public class PollySettings
{
    public bool UseJitter { get; set; } = true;

    [Required]
    [MinLength(1)]
    public string BackoffType { get; set; } = "Exponential";
}

public class AppSettings
{
    [Required]
    [MinLength(1)]
    public string SecretsFileName { get; set; } = "appsettings.secrets.json";

    [Required]
    [MinLength(1)]
    public string HealthEndpoint { get; set; } = "/health";

    [Required]
    [MinLength(1)]
    public string ServiceName { get; set; } = "batch-expire";

    [Required]
    [MinLength(1)]
    public string VersionFallback { get; set; } = "0.0.0";

    [Required]
    [MinLength(1)]
    public string ContentType { get; set; } = "application/json";

    [Required]
    [MinLength(1)]
    public string ListenerHost { get; set; } = "http://0.0.0.0";

    [Required]
    [MinLength(1)]
    public string CronExpressionRequired { get; set; } = "BatchSettings:CronExpression is required";

    [Required]
    [MinLength(1)]
    public string HealthCheckPortRequired { get; set; } = "HealthCheck:Port is required";
}


public class NotificationSettings
{
    [MinLength(1)]
    public List<int> NotificationOffsets { get; set; } = [];

    [Range(0, 365)]
    public int OverdueExpireDays { get; set; }
}

public class MongoDbSettings
{
    [Required]
    [MinLength(1)]
    public string ConnectionString { get; set; } = default!;

    [Required]
    [MinLength(1)]
    public string DatabaseName { get; set; } = default!;

    public bool UseTls { get; set; }

    [Range(1, 1000)]
    public int MaxPoolSize { get; set; }

    [Required]
    public CollectionNames CollectionNames { get; set; } = new();

    [Required]
    public LoggingSettings Logging { get; set; } = new();

    [Required]
    public ConnectionSettings Connection { get; set; } = new();

    [Required]
    public IndexSettings Indexes { get; set; } = new();

    [Required]
    public HealthCheckSettings HealthCheck { get; set; } = new();
}
public class LoggingSettings
{
    [Required]
    [MinLength(1)]
    public string CollectionName { get; set; } = "batchLogs";


    [Range(0, 3650)]
    public int TtlDays { get; set; } = 30;
}

public class CollectionNames
{
    [Required]
    [MinLength(1)]
    public string Registrations { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string Destructions { get; set; } = string.Empty;
}

public class ConnectionSettings
{
    [Range(1, 60)]
    public int ServerSelectionTimeoutSeconds { get; set; }

    public bool RetryReads { get; set; } = true;

    public bool RetryWrites { get; set; } = true;
}

public class IndexSettings
{
    [Required]
    [MinLength(1)]
    public string RegistrationStatusField { get; set; } = "validateStatus";
    public string RegistrationIdField { get; set; } = "_id";
    public string DestructionStatusField { get; set; } = "status";
    public string DestructionExpireDateField { get; set; } = "expireDate";

    [Required]
    [MinLength(1)]
    public string DestructionRegistrationIdField { get; set; } = "registrationId";

    public bool CreateInBackground { get; set; } = true;

    [Required]
    public IndexNames Names { get; set; } = new();
}

public class IndexNames
{
    public string RegistrationStatusId { get; set; } = "idx_validateStatus_id";
    public string DestructionStatus { get; set; } = "idx_status";
    public string DestructionExpireDate { get; set; } = "idx_expireDate";
    public string DestructionStatusExpireDate { get; set; } = "idx_status_expireDate";
    public string DestructionRegistrationIdUnique { get; set; } = "idx_registrationId_unique";
}

public class HealthCheckSettings
{
    public string Name { get; set; } = "mongodb";
    public string Tag { get; set; } = "ready";
    public string PingCommand { get; set; } = "ping";
    public string OkField { get; set; } = "ok";
}

public class BatchSummary
{
    public int Created { get; set; }
    public int ExistingSkipped { get; set; }
    public int Expired { get; set; }
    public int Overdue { get; set; }
}

public static class BatchConfigParser
{
    public static Dictionary<string, string?> FlattenToConfigKeys(
     BsonDocument doc,
     string sectionPrefix)
    {
        var result = new Dictionary<string, string?>(
            StringComparer.OrdinalIgnoreCase);

        // รองรับทั้ง Mongo schema แบบ:
        // 1. { data: { ... } }
        // 2. { CronExpression: ..., ApprovedStatus: ..., ... }
        var source = doc;

        if (doc.TryGetValue("data", out var data) &&
            data.IsBsonDocument)
        {
            source = data.AsBsonDocument;
        }

        foreach (var element in source.Elements)
        {
            // metadata ของ document ไม่ต้องเอาเข้า BatchSettings
            if (element.Name is "_id" or "version" or "updatedAt")
                continue;

            FlattenElement(
                element.Value,
                $"{sectionPrefix}:{element.Name}",
                result);
        }

        return result;
    }

    private static void FlattenElement(
        BsonValue value,
        string key,
        Dictionary<string, string?> result)
    {
        if (value.IsBsonDocument)
        {
            foreach (var element in value.AsBsonDocument.Elements)
            {
                FlattenElement(
                    element.Value,
                    $"{key}:{element.Name}",
                    result);
            }

            return;
        }

        if (value.IsBsonArray)
        {
            var array = value.AsBsonArray;

            for (var i = 0; i < array.Count; i++)
            {
                FlattenElement(
                    array[i],
                    $"{key}:{i}",
                    result);
            }

            return;
        }

        result[key] = value.BsonType switch
        {
            BsonType.Null => null,
            BsonType.Boolean => value.AsBoolean.ToString(),
            _ => value.ToString()
        };
    }
}

public enum ConfigRefreshResult
{
    NoChange,
    Reloaded,
    Missing,
    Unreachable,
    Invalid,
}

public class BatchConfigurationProvider : ConfigurationProvider
{
    private readonly Func<string, BsonDocument?> _fetch;
    private readonly string _section;

    private int _lastVersion = -1;
    private int _lastInvalidVersion = -1;
    private readonly object _lock = new();
    private readonly SemaphoreSlim _gate = new(1, 1); // ป้องกัน reload ซ้อน กัน

    public ConfigRefreshResult LastResult { get; private set; } = ConfigRefreshResult.Missing;

    public string StatusMessage { get; private set; } = string.Empty;

    public int LastVersion => _lastVersion;


    public BatchConfigurationProvider(
        IMongoCollection<BsonDocument> configs,
        string section)
        : this(section, id =>
            configs
                .Find(Builders<BsonDocument>.Filter.Eq("_id", id))
                .FirstOrDefault())
    {
    }

    internal BatchConfigurationProvider(
        string section,
        Func<string, BsonDocument?> fetch)
    {
        _section = section;
        _fetch = fetch;
    }


    public override void Load() => Refresh();
    public ConfigRefreshResult Refresh()
    {
        _gate.Wait();
        try
        {
            var doc = _fetch(_section);
            if (doc is null)
            {
                LastResult = ConfigRefreshResult.Missing;
                StatusMessage = $"batchexpireconfig/{_section} doc not found in Mongo";
                return LastResult;
            }

            var version =
                (doc.TryGetValue("version", out var v) && v.IsNumeric)
                    ? v.ToInt32()
                    : -1;

            lock (_lock)
            {
                // version เดิม หรือ ถอยหลัง (ห้ามลด version ตาม policy) → ไม่ต้องทำ
                if (_lastVersion >= 0 && version <= _lastVersion)
                {
                    LastResult = ConfigRefreshResult.NoChange;
                    return LastResult;
                }
            }

            var errors = RuntimeConfigValidator.Validate(doc);
            if (errors.Count > 0)
            {
                lock (_lock)
                {
                    if (version != _lastInvalidVersion)
                    {
                        _lastInvalidVersion = version;
                        LastResult = ConfigRefreshResult.Invalid;
                        StatusMessage = string.Join("; ", errors);
                    }
                    else
                    {
                        // เคย log ขอแล้ว — ไม่ spam log ถ้า version เดิมยังไม่แก้
                        LastResult = ConfigRefreshResult.NoChange;
                    }
                }
                return LastResult;
            }

            lock (_lock)
            {
                Data = BatchConfigParser.FlattenToConfigKeys(doc, _section);
                _lastVersion = version;
                _lastInvalidVersion = -1;
            }

            // แจ้ง ConfigurationRoot → IOptionsMonitor<BatchSettings> reload ค่าล่าสุด
            OnReload();

            LastResult = ConfigRefreshResult.Reloaded;
            StatusMessage = $"version={version}";
            return LastResult;
        }
        catch (Exception ex)
        {
            LastResult = ConfigRefreshResult.Unreachable;
            StatusMessage = ex.Message;
            return LastResult;
        }
        finally
        {
            _gate.Release();
        }
    }
}


public class BatchConfigurationSource : IConfigurationSource
{
    public required IMongoCollection<BsonDocument> Configs { get; init; }
    public required string Section { get; init; }
    public BatchConfigurationProvider? Provider { get; init; }
    public IConfigurationProvider Build(IConfigurationBuilder builder)
        => Provider ?? new BatchConfigurationProvider(Configs, Section);
}

public static class RuntimeConfigValidator
{
    public static IReadOnlyList<string> Validate(BsonDocument doc)
    {
        var errors = new List<string>();
        var data = doc;

        if (doc.TryGetValue("data", out var dataVal) &&
            dataVal.IsBsonDocument)
        {
            data = dataVal.AsBsonDocument;
        }

        string? Str(string key) =>
            data.TryGetValue(key, out var v) ? v.ToString() : null;
        long? Num(string key) =>
            data.TryGetValue(key, out var v) && v.IsNumeric ? v.ToInt64() : null;

        var cron = Str("CronExpression");
        if (string.IsNullOrWhiteSpace(cron))
            errors.Add("CronExpression is required");
        else if (!CronExpression.IsValidExpression(cron))
            errors.Add($"CronExpression '{cron}' is not a valid Quartz cron");

        var retry = Num("RetryCount");
        if (retry is < 0 or > 10)
            errors.Add("RetryCount must be between 0 and 10");

        var delay = Num("RetryDelaySeconds");
        if (delay is < 1 or > 60)
            errors.Add("RetryDelaySeconds must be between 1 and 60");

        var size = Num("BatchInsertSize");
        if (size is < 1 or > 20000)
            errors.Add("BatchInsertSize must be between 1 and 20000");

        if (string.IsNullOrWhiteSpace(Str("ApprovedStatus")))
            errors.Add("ApprovedStatus is required");
        if (string.IsNullOrWhiteSpace(Str("DestructionStatus")))
            errors.Add("DestructionStatus is required");
        if (string.IsNullOrWhiteSpace(Str("ExpiredStatus")))
            errors.Add("ExpiredStatus is required");
        if (string.IsNullOrWhiteSpace(Str("OverdueStatus")))
            errors.Add("OverdueStatus is required");

        if (data.TryGetValue("NotificationSettings", out var nsVal) && nsVal.IsBsonDocument)
        {
            var ns = nsVal.AsBsonDocument;

            if (ns.TryGetValue("NotificationOffsets", out var offVal))
            {
                if (offVal.IsBsonArray)
                {
                    foreach (var o in offVal.AsBsonArray)
                        if (!o.IsNumeric)
                            errors.Add("NotificationOffsets entries must be integer numbers");
                }
                else
                {
                    errors.Add("NotificationOffsets must be an array");
                }
            }

            if (ns.TryGetValue("OverdueExpireDays", out var odVal) && odVal.IsNumeric)
            {
                var days = odVal.ToInt64();
                if (days is < 0 or > 365)
                    errors.Add("OverdueExpireDays must be between 0 and 365");
            }
        }

        if (data.TryGetValue("Polly", out var pollyVal) && pollyVal.IsBsonDocument)
        {
            var polly = pollyVal.AsBsonDocument;
            if (polly.TryGetValue("BackoffType", out var btVal) &&
                string.IsNullOrWhiteSpace(btVal.ToString()))
                errors.Add("Polly.BackoffType must not be empty");
        }

        return errors;
    }
}

public class ConfigReloadHostedService : BackgroundService
{
    private readonly BatchConfigurationProvider _provider;
    private readonly ILogger<ConfigReloadHostedService> _logger;
    private readonly MessagesOptions _messages;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    public ConfigReloadHostedService(
        BatchConfigurationProvider provider,
        ILogger<ConfigReloadHostedService> logger,
        IOptions<BatchSettings> settings)
    {
        _provider = provider;
        _logger = logger;
        _messages = settings.Value.Messages;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                LogRefresh(_provider.Refresh());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, _messages.ConfigPollFailed);
            }
        }
    }

    private void LogRefresh(ConfigRefreshResult result)
    {
        switch (result)
        {
            case ConfigRefreshResult.Reloaded:
                _logger.LogInformation(
                    _messages.ConfigReloaded,
                    _provider.LastVersion);
                break;
            case ConfigRefreshResult.NoChange:
                _logger.LogDebug(
                    _messages.ConfigVersionUnchanged,
                    _provider.LastVersion);
                break;
            case ConfigRefreshResult.Missing:
                _logger.LogWarning(
                    _messages.ConfigDocMissing);
                break;
            case ConfigRefreshResult.Unreachable:
                _logger.LogWarning(
                    _messages.ConfigReadFailed,
                    _provider.StatusMessage);
                break;
            case ConfigRefreshResult.Invalid:
                _logger.LogError(
                    _messages.ConfigValidationFailed,
                    _provider.StatusMessage);
                break;
        }
    }
}

public sealed class CronReschedulerHostedService : BackgroundService
{
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly IOptionsMonitor<BatchSettings> _settings;
    private readonly ILogger<CronReschedulerHostedService> _logger;
    private readonly MessagesOptions _messages;

    private static readonly TimeSpan PollInterval =
        TimeSpan.FromSeconds(15);

    private string? _lastAppliedCron;
    private string? _lastInvalidCron;

    public CronReschedulerHostedService(
        ISchedulerFactory schedulerFactory,
        IOptionsMonitor<BatchSettings> settings,
        ILogger<CronReschedulerHostedService> logger)
    {
        _schedulerFactory = schedulerFactory;
        _settings = settings;
        _logger = logger;
        _messages = settings.CurrentValue.Messages;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ApplyIfChangedAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex, _messages.CronRescheduleFailed);
            }
        }
    }

    private async Task ApplyIfChangedAsync(CancellationToken ct)
    {
        var desired = _settings.CurrentValue.CronExpression;

        if (!CronReschedulerLogic.IsValidCron(desired))
        {
            if (_lastInvalidCron != desired)
            {
                _logger.LogWarning(
                    _messages.InvalidCron,
                    desired);
                _lastInvalidCron = desired;
            }
            return;
        }

        var scheduler = await _schedulerFactory.GetScheduler(ct);
        var triggerKey =
            new TriggerKey(_settings.CurrentValue.Quartz.TriggerIdentity);

        var trigger =
            await scheduler.GetTrigger(triggerKey, ct) as ICronTrigger;

        if (trigger is null)
        {
            _logger.LogDebug(
                _messages.TriggerNotReady,
                triggerKey);
            return;
        }

        var scheduled = trigger.CronExpressionString;

        if (!CronReschedulerLogic.NeedsReschedule(
                scheduled, desired, _lastAppliedCron))
        {
            if (string.Equals(scheduled, desired, StringComparison.Ordinal))
                _lastAppliedCron = desired;
            return;
        }

        var newTrig = trigger.GetTriggerBuilder()
            .WithCronSchedule(
                desired,
                x => x.WithMisfireHandlingInstructionDoNothing())
            .Build();

        await scheduler.RescheduleJob(triggerKey, newTrig, ct);

        _lastAppliedCron = desired;
        _logger.LogInformation(
            _messages.TriggerRescheduled,
            triggerKey, scheduled, desired);
    }
}

public static class CronReschedulerLogic
{
    public static bool NeedsReschedule(
        string? scheduledCron,
        string? desiredCron,
        string? lastApplied)
    {
        if (string.IsNullOrWhiteSpace(desiredCron))
            return false;

        if (string.Equals(desiredCron, lastApplied, StringComparison.Ordinal))
            return false;

        if (string.Equals(desiredCron, scheduledCron, StringComparison.Ordinal))
            return false;

        return true;
    }

    public static bool IsValidCron(string cron)
    {
        return !string.IsNullOrWhiteSpace(cron) &&
               CronExpression.IsValidExpression(cron);
    }
}
