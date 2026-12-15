using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Quartz;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;

namespace batch.Config;

public class NotiSettings
{
    [Required]
    [MinLength(1)]
    public string CronExpression { get; set; } = default!;

    [Range(0, 365)]
    public int BeforeExpireDays { get; set; }


    [Range(1, 64)]
    public int ClaimConcurrency { get; set; } = 16;



    public bool EnableConsoleUI { get; set; } = true;


    [Range(25, 5000)]
    public int ProgressRenderIntervalMs { get; set; } = 150;


    public int ProgressLogIntervalMs { get; set; } = 10_000;


    [Range(1, 500)]
    public int ProgressBarWidth { get; set; } = 40;

    [Required]
    [MinLength(1)]
    public string TimeZoneId { get; set; } = "Asia/Bangkok";


    [Required]
    [MinLength(1)]
    public string WindowsTimeZoneId { get; set; } = "SE Asia Standard Time";

    [Required]
    public PollySettings Polly { get; set; } = new();

    [Required]
    public QuartzSettings Quartz { get; set; } = new();

    [Required]
    public List<string> DestroyedStatuses { get; set; } = [];
    public Dictionary<string, List<string>> DepartmentRecipients { get; set; } = new();


    public Dictionary<string, string> MakerCodePrefixDepartments { get; set; } = new();


    public bool GuardUnknownDepartment { get; set; } = true;
    public bool EnableMakerNotification { get; set; } = true;
    public bool FallbackToDepartmentIfMakerNotFound { get; set; } = true;
}

public class PollySettings
{
    [Range(0, 10)]
    public int RetryCount { get; set; }

    [Range(1, 60)]
    public int RetryDelaySeconds { get; set; }

    public bool UseJitter { get; set; } = true;

    [Required]
    [MinLength(1)]
    public string BackoffType { get; set; } = "Exponential";
}

public class QuartzSettings
{
    [Required]
    [MinLength(1)]
    public string TriggerIdentity { get; set; } = "BatNotiTrigger";

    public bool WaitForJobsToComplete { get; set; } = true;
}

public class EmailSettings
{

    [Required]
    [MinLength(1)]
    public string SenderName { get; set; } = "DCR Notification";


    [Required]
    [MinLength(1)]
    public string ChannelName { get; set; } = "email";



    public List<string> DefaultTo { get; set; } = [];



    [Required]
    [MinLength(1)]
    public Dictionary<string, SmtpProfile> Senders { get; set; } = new();
    public Dictionary<string, string> DepartmentSenders { get; set; } = new();
    public bool AcceptInvalidCertificates { get; set; } = false;
    public int MinDelayMs { get; set; } = 500;
}

public class SmtpProfile
{
    [Required]
    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 465;

    [Required]
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";

    public string? PasswordEnv { get; set; }

    [Required]
    public string FromEmail { get; set; } = "";

    public string FromName { get; set; } = "DCR System";

    public bool UseSsl { get; set; } = true;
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
    public ScheduleFields ScheduleFields { get; set; } = new();

    [Required]
    public IndexSettings Indexes { get; set; } = new();

    [Required]
    public HealthCheckSettings HealthCheck { get; set; } = new();
}

public class CollectionNames
{
    [Required]
    [MinLength(1)]
    public string Destructions { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string FailedNotifications { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string NotificationSender { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    public string DeletedDestructions { get; set; } = string.Empty;
    [Required]
    [MinLength(1)]
    public string DeletedDestructionRefField { get; set; } = "destructionId";
    
    [Required]
    [MinLength(1)]
    public string DepartmentLevel { get; set; } = "department_level";

    [Required]
    [MinLength(1)]
    public string Users { get; set; } = "users";
}

public class LoggingSettings
{
    [Required]
    [MinLength(1)]
    public string CollectionName { get; set; } = "batchLogs";


    [Range(0, 3650)]
    public int TtlDays { get; set; } = 30;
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
    public string ExpireDateField { get; set; } = "expireDate";

    [Required]
    [MinLength(1)]
    public string NotiScheduleField { get; set; } = "notificationSchedules.notificationDate";

    [Required]
    [MinLength(1)]
    public string CreatedAtField { get; set; } = "createdAt";

    [Required]
    [MinLength(1)]
    public string StatusField { get; set; } = "status";

    public bool CreateInBackground { get; set; } = true;

    [Required]
    public IndexNames Names { get; set; } = new();
}

public class ScheduleFields
{
    [Required]
    [MinLength(1)]
    public string ArrayPath { get; set; } = "NotificationSchedules";

    [Required]
    [MinLength(1)]
    public string NotificationDateField { get; set; } = "notificationDate";

    [Required]
    [MinLength(1)]
    public string IsSentField { get; set; } = "isSent";

    [Required]
    [MinLength(1)]
    public string SentDateField { get; set; } = "sentDate";

    [Required]
    [MinLength(1)]
    public string IsProcessingField { get; set; } = "isProcessing";
}

public class IndexNames
{
    public string ExpireDate { get; set; } = "idx_expireDate";
    public string NotiDate { get; set; } = "idx_notiDate";
    public string CreatedAt { get; set; } = "idx_createdAt";
    public string StatusNotiDate { get; set; } = "idx_status_notiDate";
}

public class HealthCheckSettings
{
    public string Name { get; set; } = "mongodb";
    public string Tag { get; set; } = "ready";
    public string DatabaseName { get; set; } = "admin";
    public string PingCommand { get; set; } = "ping";
    public string OkField { get; set; } = "ok";


    [Required]
    [MinLength(1)]
    public string ListenerHost { get; set; } = "http://localhost";

    [Required]
    [MinLength(1)]
    public string ContentType { get; set; } = "application/json";
}

public class MessagesOptions
{

    public string BatchTerminated { get; set; } = "batch-noti terminated unexpectedly";
    /// <summary>อีเมลผู้รับแจ้งเตือนเมื่อ batch ตาย abruptly (เว้นว่าง = ไม่ส่ง alert)</summary>
    public string AlertEmailTo { get; set; } = "";
    public string CronRequired { get; set; } = "NotiSettings:CronExpression is required";
    public string IndexInitSuccess { get; set; } = "Mongo indexes initialized successfully";
    public string IndexInitFailed { get; set; } = "Mongo index initialization failed (non-fatal)";
    public string HealthyMessage { get; set; } = "MongoDB connection OK";
    public string UnhealthyMessage { get; set; } = "MongoDB connection failed";
    public string HcPortRequired { get; set; } = "HealthCheck:Port is required";
    public string HcStarted { get; set; } = "Health check listener started on port {Port}";
    public string HcStartFailed { get; set; } = "Could not start health check listener on port {Port}. Health checks will be logging-only.";
    public string HcRequestFailed { get; set; } = "Health check request failed";
    public string BadStatus { get; set; } = "Failed to connect to MongoDB";
    public string NoRecords { get; set; } = "No records found.";
    public string DestructionsSummaryHeader { get; set; } = "";
    public string BatchDoneLog { get; set; } = "Batch done in {Ms}ms";
    public string BatchCancelled { get; set; } = "Batch was cancelled";
    public string BatchFailed { get; set; } = "Batch failed unexpectedly";
    public string NoPendingNoti { get; set; } = "No pending notifications";
    public string AllClaimed { get; set; } = "All pending schedules were claimed by another instance (conflicts: {Count})";
    public string DlqErrorMessage { get; set; } = "Notification send failed after batch attempt";
    public string MongoRetry { get; set; } = "MongoDB retry {Attempt}/{Max}";
    public string DestructionsSummary { get; set; } = "Destruction Summary | Total={Total:N0} | Expired={Expired:N0} | ExpiringIn{Days}Days={Expiring:N0} | StillValid={Valid:N0}";
    public string UnknownDepartment { get; set; } = "ไม่ระบุแผนก";
    public string SendingDepartment { get; set; } = "Sending department [{Dept}] — {Count} items";
    public string DeptSent { get; set; } = "Dept [{Dept}] sent successfully ({Count} items)";
    public string DeptFailed { get; set; } = "Dept [{Dept}] FAILED ({Count} items) — will retry | Error={Error}";
    public string DeptGuarded { get; set; } = "Dept [{Dept}] GUARDED ({Count} items) — no recipient mapping, written to DLQ";
    public string DlqUnknownDeptReason { get; set; } = "Skipped: department has no recipient mapping (GuardUnknownDepartment)";
    public string DlqWriteFailed { get; set; } = "Failed to write {Count} items to DLQ";
    public string BatchSummaryLog { get; set; } = "Notifications processed | DeptGroups={DeptCount} | Sent={Sent} | Failed={Failed} | Guarded={Guarded} | Conflicts={Conflicts} | GroupedBy=Department";
    public string BatchStartedLog { get; set; } = "═══ Notification Batch Started ═══";
    public string BatchRunHeaderLog { get; set; } = "RunId={RunId} | GroupBy={GroupBy}";
    public string PendingSummaryLog { get; set; } = "Pending notifications | Items={Items} | Departments={Departments}";
    public string ProgressLog { get; set; } = "Progress | {Done}/{Total} ({Percent:0.0}%) | Sent={Sent} | Failed={Failed}";
    public string BatchCompletedLog { get; set; } = "Notification batch completed | RunId={RunId} | Sent={Sent} | Failed={Failed} | Duration={Duration}s";
    public string MetadataType { get; set; } = "daily-digest";
    public string MetadataTypeKey { get; set; } = "type";
    public string MetadataDepartmentKey { get; set; } = "department";
    public string MetadataItemCountKey { get; set; } = "itemCount";
    public string MetadataOverdueCountKey { get; set; } = "overdueCount";
    public string MetadataTodayCountKey { get; set; } = "todayCount";
    public string MetadataUpcomingCountKey { get; set; } = "upcomingCount";
    public string NoRecipient { get; set; } = "No recipient (To) configured — email skipped";
    public string NoSenderConfigured { get; set; } = "No sender account configured — email skipped";
    public string EmailSent { get; set; } = "Email sent | To={To} | Subject=\"{Subject}\"";
    public string EmailTimedOut { get; set; } = "Email send timed out";
    public string EmailFailed { get; set; } = "Email failed for {To}";
    public string EmailConnectFailed { get; set; } = "SMTP connection failed for account {Account}";
    public string EmailSaved { get; set; } = "Inserted notification {Id} → notificationSender | Subject=\"{Subject}\"";
    public string EmailSaveFailed { get; set; } = "Email sent but failed to save to notificationSender | To={To} | Subject=\"{Subject}\"";
    public string DigestSubjectDept { get; set; } = "[DCR-แผนก{Dept}] พบ {Count} รายการ (เลยกำหนด {Overdue} | วันนี้ {Today} | เตือน {Upcoming})";
    public string DigestSubjectDefault { get; set; } = "[DCR-สรุปรายวัน] พบ {Count} รายการ (เลยกำหนด {Overdue} | วันนี้ {Today} | เตือน {Upcoming})";
    public string DigestHeaderDefault { get; set; } = "สรุปการแจ้งเตือนประจำวัน";
    public string DigestHeaderDept { get; set; } = "สรุปการแจ้งเตือน — แผนก {Dept}";
    public string DigestActionRequired { get; set; } = "{Count} รายการที่ต้องดำเนินการ";
    public string DigestCountFormat { get; set; } = "{Count} รายการ";
    public string DigestOverdueTitle { get; set; } = "🚨 เลยกำหนด";
    public string DigestTodayTitle { get; set; } = "⏰ ครบกำหนดวันนี้";
    public string DigestUpcomingTitle { get; set; } = "🔔 กำลังจะหมดอายุ";
    public string DigestOverdueCard { get; set; } = "เลยกำหนด";
    public string DigestTodayCard { get; set; } = "วันนี้ครบกำหนด";
    public string DigestUpcomingCard { get; set; } = "กำลังจะหมดอายุ";
    public string DigestColNo { get; set; } = "#";
    public string DigestColDocument { get; set; } = "เอกสาร";
    public string DigestColDepartment { get; set; } = "แผนก";
    public string DigestColOwner { get; set; } = "ผู้รับผิดชอบ";
    public string DigestColNotiDate { get; set; } = "วันที่แจ้ง";
    public string DigestColExpireDate { get; set; } = "หมดอายุ";
    public string DigestColOverdueDays { get; set; } = "เกิน (วัน)";
    public string DigestColStatus { get; set; } = "สถานะ";
    public string DigestColRemainingDays { get; set; } = "เหลือ (วัน)";
    public string DigestTodayBadge { get; set; } = "⚠️ วันนี้";
    public string DigestFooterAuto { get; set; } = "📌 การแจ้งเตือนอัตโนมัติจากระบบ DCR — ไม่ต้องตอบกลับ";
    public string DigestFooterIgnore { get; set; } = "⚠️ หากดำเนินการเรียบร้อยแล้ว สามารถละเว้นข้อความนี้ได้";
    public string DigestTextRowsHeader { get; set; } = "เอกสาร | แผนก | ผู้รับผิดชอบ | วันที่แจ้ง | หมดอายุ | {DayLabel} (วัน)";
    public string DigestTextOverdueLabel { get; set; } = "เกิน";
    public string DigestTextTodayLabel { get; set; } = "วันนี้";
    public string DigestTextRemainingLabel { get; set; } = "เหลือ";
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
    public string ConfigUnavailableFatal { get; set; } = "Cannot start: runtime config unavailable in Mongo ({Status}: {Message}). Insert batchnoticonfig/NotiSettings first (see README).";

    [Required]
    public NotiUiMessages Ui { get; set; } = new();
}

public class NotiUiMessages
{
    [Required]
    [MinLength(1)]
    public string SpinnerChars { get; set; } = "⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏";

    [Required]
    [MinLength(1)]
    public string ProgressTitle { get; set; } = "Sending notifications";

    [Required]
    [MinLength(1)]
    public string ProgressLineTemplate { get; set; } = "{Spinner} {Title} | Dept {DeptIndex}/{DeptTotal} | {Bar} {Percent:0.0}% | Sent={Sent} Failed={Failed} | {Elapsed:0.0}s";
    [Required]
    [MinLength(1)]
    public string ProgressFallbackTemplate { get; set; } = "⏱ {Title}: {Percent:0.0}% | Sent={Sent} | Failed={Failed} | {Elapsed:0.0}s";

    [Required]
    [MinLength(1)]
    public string BarFilledChar { get; set; } = "█";

    [Required]
    [MinLength(1)]
    public string BarEmptyChar { get; set; } = "░";

    [Range(25, 5000)]
    public int RenderIntervalMinMs { get; set; } = 100;

    [Range(1, 200)]
    public int BarMinWidth { get; set; } = 10;

    [Range(1, 500)]
    public int BarFallbackWidth { get; set; } = 40;

    [Range(0, 100)]
    public int BarWindowMarginChars { get; set; } = 60;

    [Range(1, 200)]
    public int BarClampMaxWidth { get; set; } = 20;

    public List<string> SummaryBoxLines { get; set; } = [];

    [Required]
    [MinLength(1)]
    public string SummaryPanelTitle { get; set; } = "NOTIFICATION BATCH COMPLETED";

    [Required]
    [MinLength(1)]
    public string SummaryPanelMetricColumn { get; set; } = "Metric";

    [Required]
    [MinLength(1)]
    public string SummaryPanelValueColumn { get; set; } = "Value";
    public List<string> SummaryPanelRows { get; set; } = [];

    [Required]
    [MinLength(1)]
    public string LiveWaitingTemplate { get; set; } = "{Spinner} Waiting... next run in {Countdown}";

    [Required]
    [MinLength(1)]
    public string LiveWaitingNoScheduleTemplate { get; set; } = "{Spinner} ⏳ Waiting for scheduler...";
}














public static class NotiConfigParser
{
    public static Dictionary<string, string?> FlattenToConfigKeys(
        BsonDocument doc,
        string sectionPrefix)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (!doc.TryGetValue("data", out var data) || !data.IsBsonDocument)
            return result;

        var json = data.ToJson();

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var config = new ConfigurationBuilder()
            .AddJsonStream(stream)
            .Build();

        foreach (var kv in config.AsEnumerable())
        {
            result[string.IsNullOrEmpty(sectionPrefix)
                ? kv.Key
                : $"{sectionPrefix}:{kv.Key}"] = kv.Value;
        }

        return result;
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







public class NotiConfigurationProvider : ConfigurationProvider
{
    private readonly Func<string, BsonDocument?> _fetch;
    private readonly string _section;

    private int _lastVersion = -1;
    private int _lastInvalidVersion = -1;
    private readonly object _lock = new();
    private readonly SemaphoreSlim _gate = new(1, 1);

    public ConfigRefreshResult LastResult { get; private set; } = ConfigRefreshResult.Missing;
    public string StatusMessage { get; private set; } = string.Empty;
    public int LastVersion => _lastVersion;


    public NotiConfigurationProvider(
        IMongoCollection<BsonDocument> configs,
        string section)
        : this(section, id =>
            configs
                .Find(Builders<BsonDocument>.Filter.Eq("_id", id))
                .FirstOrDefault())
    {
    }


    internal NotiConfigurationProvider(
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
                StatusMessage = $"batchnoticonfig/{_section} doc not found in Mongo";
                return LastResult;
            }

            var version =
                (doc.TryGetValue("version", out var v) && v.IsNumeric)
                    ? v.ToInt32()
                    : -1;

            lock (_lock)
            {
                if (_lastVersion >= 0 && version <= _lastVersion)
                {
                    LastResult = ConfigRefreshResult.NoChange;
                    return LastResult;
                }
            }

            var errors = NotiRuntimeConfigValidator.Validate(doc);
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
                        LastResult = ConfigRefreshResult.NoChange;
                    }
                }
                return LastResult;
            }

            lock (_lock)
            {
                Data = NotiConfigParser.FlattenToConfigKeys(doc, string.Empty);
                _lastVersion = version;
                _lastInvalidVersion = -1;
            }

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



public class NotiConfigurationSource : IConfigurationSource
{
    public required IMongoCollection<BsonDocument> Configs { get; init; }
    public required string Section { get; init; }


    public NotiConfigurationProvider? Provider { get; init; }

    public IConfigurationProvider Build(IConfigurationBuilder builder)
        => Provider ?? new NotiConfigurationProvider(Configs, Section);
}





public static class NotiRuntimeConfigValidator
{
    public static IReadOnlyList<string> Validate(BsonDocument doc)
    {
        var errors = new List<string>();

        if (!doc.TryGetValue("data", out var dataVal) || !dataVal.IsBsonDocument)
        {
            errors.Add("data is missing or not a document");
            return errors;
        }

        var data = dataVal.AsBsonDocument;

        if (!data.TryGetValue("NotiSettings", out var nsVal) || !nsVal.IsBsonDocument)
        {
            errors.Add("NotiSettings section missing in data");
            return errors;
        }

        var ns = nsVal.AsBsonDocument;

        string? Str(string key) =>
            ns.TryGetValue(key, out var v) ? v.ToString() : null;
        long? Num(string key) =>
            ns.TryGetValue(key, out var v) && v.IsNumeric ? v.ToInt64() : null;

        var cron = Str("CronExpression");
        if (string.IsNullOrWhiteSpace(cron))
            errors.Add("CronExpression is required");
        else if (!CronExpression.IsValidExpression(cron))
            errors.Add($"CronExpression '{cron}' is not a valid Quartz cron");

        var before = Num("BeforeExpireDays");
        if (before is < 0 or > 365)
            errors.Add("BeforeExpireDays must be between 0 and 365");

        var concurrency = Num("ClaimConcurrency");
        if (concurrency is < 1 or > 64)
            errors.Add("ClaimConcurrency must be between 1 and 64");

        var render = Num("ProgressRenderIntervalMs");
        if (render is < 25 or > 5000)
            errors.Add("ProgressRenderIntervalMs must be between 25 and 5000");

        var bar = Num("ProgressBarWidth");
        if (bar is < 1 or > 500)
            errors.Add("ProgressBarWidth must be between 1 and 500");

        if (string.IsNullOrWhiteSpace(Str("TimeZoneId")))
            errors.Add("TimeZoneId is required");
        if (string.IsNullOrWhiteSpace(Str("WindowsTimeZoneId")))
            errors.Add("WindowsTimeZoneId is required");

        if (ns.TryGetValue("Polly", out var pollyVal) && pollyVal.IsBsonDocument)
        {
            var polly = pollyVal.AsBsonDocument;
            long? PollyNum(string key) =>
                polly.TryGetValue(key, out var v) && v.IsNumeric ? v.ToInt64() : null;

            var retry = PollyNum("RetryCount");
            if (retry is < 0 or > 10)
                errors.Add("Polly.RetryCount must be between 0 and 10");

            var delay = PollyNum("RetryDelaySeconds");
            if (delay is < 1 or > 60)
                errors.Add("Polly.RetryDelaySeconds must be between 1 and 60");
        }


        if (!data.TryGetValue("Messages", out var msgVal) || !msgVal.IsBsonDocument)
            errors.Add("Messages section missing in data");

        return errors;
    }
}







public class ConfigReloadHostedService : BackgroundService
{
    private readonly NotiConfigurationProvider _provider;
    private readonly ILogger<ConfigReloadHostedService> _logger;
    private readonly MessagesOptions _messages;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    public ConfigReloadHostedService(
        NotiConfigurationProvider provider,
        ILogger<ConfigReloadHostedService> logger,
        IOptions<MessagesOptions> messages)
    {
        _provider = provider;
        _logger = logger;
        _messages = messages.Value;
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
                _logger.LogInformation(_messages.ConfigReloaded, _provider.LastVersion);
                break;
            case ConfigRefreshResult.NoChange:
                _logger.LogDebug(_messages.ConfigVersionUnchanged, _provider.LastVersion);
                break;
            case ConfigRefreshResult.Missing:
                _logger.LogWarning(_messages.ConfigDocMissing);
                break;
            case ConfigRefreshResult.Unreachable:
                _logger.LogWarning(_messages.ConfigReadFailed, _provider.StatusMessage);
                break;
            case ConfigRefreshResult.Invalid:
                _logger.LogError(_messages.ConfigValidationFailed, _provider.StatusMessage);
                break;
        }
    }
}






public sealed class CronReschedulerHostedService : BackgroundService
{
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly IOptionsMonitor<NotiSettings> _settings;
    private readonly ILogger<CronReschedulerHostedService> _logger;
    private readonly MessagesOptions _messages;

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);

    private string? _lastAppliedCron;
    private string? _lastInvalidCron;

    public CronReschedulerHostedService(
        ISchedulerFactory schedulerFactory,
        IOptionsMonitor<NotiSettings> settings,
        ILogger<CronReschedulerHostedService> logger,
        IOptions<MessagesOptions> messages)
    {
        _schedulerFactory = schedulerFactory;
        _settings = settings;
        _logger = logger;
        _messages = messages.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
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
                _logger.LogWarning(ex, _messages.CronRescheduleFailed);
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
                _logger.LogWarning(_messages.InvalidCron, desired);
                _lastInvalidCron = desired;
            }
            return;
        }

        var scheduler = await _schedulerFactory.GetScheduler(ct);
        var triggerKey = new TriggerKey(_settings.CurrentValue.Quartz.TriggerIdentity);

        var trigger = await scheduler.GetTrigger(triggerKey, ct) as ICronTrigger;

        if (trigger is null)
        {
            _logger.LogDebug(_messages.TriggerNotReady, triggerKey);
            return;
        }

        var scheduled = trigger.CronExpressionString;

        if (!CronReschedulerLogic.NeedsReschedule(scheduled, desired, _lastAppliedCron))
        {
            if (string.Equals(scheduled, desired, StringComparison.Ordinal))
                _lastAppliedCron = desired;
            return;
        }

        var newTrig = trigger.GetTriggerBuilder()
            .WithCronSchedule(desired, x => x.WithMisfireHandlingInstructionDoNothing())
            .Build();

        await scheduler.RescheduleJob(triggerKey, newTrig, ct);

        _lastAppliedCron = desired;
        _logger.LogInformation(_messages.TriggerRescheduled, triggerKey, scheduled, desired);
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

    public static bool IsValidCron(string? cron)
    {
        return !string.IsNullOrWhiteSpace(cron) &&
               CronExpression.IsValidExpression(cron);
    }
}
