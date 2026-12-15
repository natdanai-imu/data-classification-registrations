using batch.Interfaces;
using batch.Models;
using batch.Models.Entities;
using batch.Config;
using batch.Repositories;
using batch.Services;
using batch.Services.Templates;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace Batch.Noti.Tests;





public class BatNotiServiceTests : IDisposable
{
    private static readonly string TestDbName =
        $"Data_Classification_Test_Service_{Guid.NewGuid():N}"[..43];

    private readonly IMongoClient _client;
    private readonly IMongoDatabase _db;
    private readonly IMongoCollection<DataDestruction> _destructions;
    private readonly IMongoCollection<FailedNotification> _failed;
    private readonly FakeSender _sender;
    private readonly BatNotiService _service;

    public BatNotiServiceTests()
    {
        MongoTestSetup.EnsureDateTimeUtcSerializer();
        _client = new MongoClient("mongodb://localhost:27017/");
        _db = _client.GetDatabase(TestDbName);
        _destructions = _db.GetCollection<DataDestruction>("destructions");
        _failed = _db.GetCollection<FailedNotification>("failedNotifications");

        var mongoOptions = Options.Create(new MongoDbSettings
        {
            ConnectionString = "mongodb://localhost:27017/",
            DatabaseName = TestDbName,
            CollectionNames = new CollectionNames
            {
                Destructions = "destructions",
                FailedNotifications = "failedNotifications",
                NotificationSender = "notificationSender",
                DeletedDestructions = "deleted_destructions",
                DeletedDestructionRefField = "destructionId"
            },
            Connection = new ConnectionSettings { ServerSelectionTimeoutSeconds = 3 }
        });

        var notiOptions = Options.Create(new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            Polly = new PollySettings
            {
                RetryCount = 1,
                RetryDelaySeconds = 1,
                UseJitter = false,
                BackoffType = "Exponential"
            },
            Quartz = new QuartzSettings { TriggerIdentity = "test", WaitForJobsToComplete = true },
            DestroyedStatuses = [],
            DepartmentRecipients = new Dictionary<string, List<string>>
            {
                ["ITL2_INFRA"] = ["it@test.com"]
            }
        });

        _sender = new FakeSender();

        _service = new BatNotiService(
            new DestructionsRepository(_client, mongoOptions),
            new FailedNotificationRepository(_client, mongoOptions),
            _sender,
            notiOptions,
            Options.Create(new MessagesOptions()),
            NullLogger<BatNotiService>.Instance,
            new DailyDigestTemplate(Options.Create(new MessagesOptions())),
            new BatchSummaryRenderer(
                Options.Create(new MessagesOptions()),
                notiOptions),
            _db);
    }

    private BatNotiService BuildServiceWithSettings(NotiSettings settings) =>
        new(
            new DestructionsRepository(_client,
                Options.Create(new MongoDbSettings
                {
                    ConnectionString = "mongodb://localhost:27017/",
                    DatabaseName = TestDbName,
                    CollectionNames = new CollectionNames
                    {
                        Destructions = "destructions",
                        FailedNotifications = "failedNotifications",
                        NotificationSender = "notificationSender",
                        DeletedDestructions = "deleted_destructions",
                        DeletedDestructionRefField = "destructionId"
                    },
                    Connection = new ConnectionSettings { ServerSelectionTimeoutSeconds = 3 }
                })),
            new FailedNotificationRepository(_client,
                Options.Create(new MongoDbSettings
                {
                    ConnectionString = "mongodb://localhost:27017/",
                    DatabaseName = TestDbName,
                    CollectionNames = new CollectionNames
                    {
                        Destructions = "destructions",
                        FailedNotifications = "failedNotifications",
                        NotificationSender = "notificationSender",
                        DeletedDestructions = "deleted_destructions",
                        DeletedDestructionRefField = "destructionId"
                    },
                    Connection = new ConnectionSettings { ServerSelectionTimeoutSeconds = 3 }
                })),
            _sender,
            Options.Create(settings),
            Options.Create(new MessagesOptions()),
            NullLogger<BatNotiService>.Instance,
            new DailyDigestTemplate(Options.Create(new MessagesOptions())),
            new BatchSummaryRenderer(
                Options.Create(new MessagesOptions()),
                Options.Create(settings)),
            _db);

    public void Dispose()
    {
        _db.DropCollection("destructions");
        _db.DropCollection("failedNotifications");
        _db.DropCollection("notificationSender");
    }

    private ObjectId InsertDoc(
        string department = "ITL2_INFRA",
        string status = "Pending",
        int offsetDays = -15,
        bool sent = false,
        bool processing = false,
        string makerCode = "M-1")
    {
        var doc = new DataDestruction
        {
            Id = ObjectId.GenerateNewId(),
            RegistrationId = ObjectId.GenerateNewId(),
            ExpireDate = DateTime.UtcNow.AddDays(10),
            CreatedDate = DateTime.UtcNow,
            Status = status,
            Department = department,
            DocumentName = $"เอกสาร-{Guid.NewGuid():N}"[..20],
            MakerName = "Maker",
            MakerCode = makerCode,
            NotificationSchedules =
            [
                new NotificationSchedule
                {
                    NotificationDate = DateTime.UtcNow.AddDays(-1),
                    OffsetDays = offsetDays,
                    IsSent = sent,
                    IsProcessing = processing
                }
            ]
        };

        _destructions.InsertOne(doc);
        return doc.Id;
    }

    [SkippableFact]
    public async Task RunAsync_Success_GroupedByDepartment_AndMarksSent()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var id1 = InsertDoc();
        var id2 = InsertDoc();

        await _service.RunAsync(CancellationToken.None);


        var message = Assert.Single(_sender.Received);
        Assert.Contains("ITL2_INFRA", message.Subject);
        Assert.Contains("2 รายการ", message.Subject);
        Assert.NotEmpty(message.HtmlBody!);
        Assert.NotEmpty(message.Body);
        Assert.Equal("it@test.com", message.To);


        foreach (var id in new[] { id1, id2 })
        {
            var doc = await _destructions.Find(x => x.Id == id).FirstAsync();
            var schedule = Assert.Single(doc.NotificationSchedules);
            Assert.True(schedule.IsSent);
            Assert.False(schedule.IsProcessing);
            Assert.NotNull(schedule.SentDate);
        }


        Assert.Equal(0, await _failed.CountDocumentsAsync(FilterDefinition<FailedNotification>.Empty));
    }

    [SkippableFact]
    public async Task RunAsync_Failure_RevertsProcessing_AndWritesDlqWithError()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var id = InsertDoc();
        _sender.Handler = (_, _) => Task.FromResult(NotificationSendResult.Fail("SMTP 535 bad credentials"));

        await _service.RunAsync(CancellationToken.None);


        var doc = await _destructions.Find(x => x.Id == id).FirstAsync();
        var schedule = Assert.Single(doc.NotificationSchedules);
        Assert.False(schedule.IsProcessing);
        Assert.False(schedule.IsSent);


        var dlq = await _failed.Find(FilterDefinition<FailedNotification>.Empty).ToListAsync();
        var entry = Assert.Single(dlq);
        Assert.Equal("SMTP 535 bad credentials", entry.ErrorMessage);
        Assert.Equal("ITL2_INFRA", entry.Department);
        Assert.Equal(id, entry.DestructionId);
    }

    [SkippableFact]
    public async Task RunAsync_ExpiredStatus_StillSent_WhenDestroyedStatusesEmpty()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");



        InsertDoc(status: "Expired", offsetDays: 7);

        await _service.RunAsync(CancellationToken.None);

        var message = Assert.Single(_sender.Received);
        Assert.Contains("ITL2_INFRA", message.Subject);
        Assert.Contains("1 รายการ", message.Subject);
    }



    [SkippableFact]
    public async Task RunAsync_UnknownDeptWithGuard_WritesDlq_AndDoesNotSendToDefault()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");



        var settings = new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            Polly = new PollySettings { RetryCount = 1, RetryDelaySeconds = 1, UseJitter = false, BackoffType = "Exponential" },
            Quartz = new QuartzSettings { TriggerIdentity = "test", WaitForJobsToComplete = true },
            DestroyedStatuses = [],
            GuardUnknownDepartment = true,
            MakerCodePrefixDepartments = new Dictionary<string, string>(),
            DepartmentRecipients = new Dictionary<string, List<string>>()
        };
        var docId = InsertDoc(department: "", makerCode: "ITL2-062");

        await BuildServiceWithSettings(settings).RunAsync(CancellationToken.None);


        Assert.Empty(_sender.Received);


        var doc = await _destructions.Find(x => x.Id == docId).FirstAsync();
        var schedule = Assert.Single(doc.NotificationSchedules);
        Assert.True(schedule.IsSent);
        Assert.False(schedule.IsProcessing);


        var dlq = await _failed.Find(FilterDefinition<FailedNotification>.Empty).ToListAsync();
        var entry = Assert.Single(dlq);
        Assert.Equal(docId, entry.DestructionId);
        Assert.Contains("no recipient mapping", entry.ErrorMessage);
        Assert.Equal("ไม่ระบุแผนก", entry.Department);
    }

    [SkippableFact]
    public async Task RunAsync_UnknownDeptWithoutGuard_FallsBackToDefaultTo()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var settings = new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            Polly = new PollySettings { RetryCount = 1, RetryDelaySeconds = 1, UseJitter = false, BackoffType = "Exponential" },
            Quartz = new QuartzSettings { TriggerIdentity = "test", WaitForJobsToComplete = true },
            DestroyedStatuses = [],
            GuardUnknownDepartment = false,
            MakerCodePrefixDepartments = new Dictionary<string, string>(),
            DepartmentRecipients = new Dictionary<string, List<string>>()
        };
        InsertDoc(department: "", makerCode: "X-1");

        await BuildServiceWithSettings(settings).RunAsync(CancellationToken.None);



        var message = Assert.Single(_sender.Received);
    }

    [SkippableFact]
    public async Task RunAsync_EmptyDept_MakerCodePrefixResolved_ViaMapping()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");


        var settings = new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            Polly = new PollySettings { RetryCount = 1, RetryDelaySeconds = 1, UseJitter = false, BackoffType = "Exponential" },
            Quartz = new QuartzSettings { TriggerIdentity = "test", WaitForJobsToComplete = true },
            DestroyedStatuses = [],
            GuardUnknownDepartment = true,
            MakerCodePrefixDepartments = new Dictionary<string, string> { ["ITL2"] = "ITL2_INFRA" },
            DepartmentRecipients = new Dictionary<string, List<string>> { ["ITL2_INFRA"] = ["it@test.com", "backup@test.com"] }
        };
        var id = InsertDoc(department: "", makerCode: "ITL2-123");

        await BuildServiceWithSettings(settings).RunAsync(CancellationToken.None);

        var message = Assert.Single(_sender.Received);
        Assert.Contains("ITL2_INFRA", message.Subject);
        Assert.Equal("it@test.com", message.To);
        Assert.Equal(["it@test.com", "backup@test.com"], message.Recipients);


        Assert.Equal(0, await _failed.CountDocumentsAsync(FilterDefinition<FailedNotification>.Empty));
        _ = id;
    }
}

internal sealed class FakeSender : INotificationSender
{
    public string Channel => "fake";

    public Func<NotificationMessage, CancellationToken, Task<NotificationSendResult>> Handler { get; set; } =
        (_, _) => Task.FromResult(NotificationSendResult.Ok());

    public List<NotificationMessage> Received { get; } = [];

    public Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        Received.Add(message);
        return Handler(message, ct);
    }
}
