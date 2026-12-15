using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using batch.Config;
using batch.Interfaces;
using batch.Models;
using batch.Models.Entities;
using batch.Repositories;
using batch.Services;
using batch.Services.Templates;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace Batch.Noti.Tests;

public class MakerNotificationTests : IDisposable
{
    private const string TestDbName = "BatchNoti_MakerTests";
    private readonly IMongoClient _client;
    private readonly IMongoDatabase _db;
    private readonly IMongoCollection<DataDestruction> _destructions;
    private readonly IMongoCollection<FailedNotification> _failed;
    private readonly IMongoCollection<BsonDocument> _users;
    private readonly FakeSender _sender;

    public MakerNotificationTests()
    {
        MongoTestSetup.EnsureDateTimeUtcSerializer();
        _client = new MongoClient("mongodb://localhost:27017/");
        _db = _client.GetDatabase(TestDbName);
        _destructions = _db.GetCollection<DataDestruction>("destructions");
        _failed = _db.GetCollection<FailedNotification>("failedNotifications");
        _users = _db.GetCollection<BsonDocument>("users");
        _sender = new FakeSender();
    }

    public void Dispose()
    {
        _db.DropCollection("destructions");
        _db.DropCollection("failedNotifications");
        _db.DropCollection("notificationSender");
        _db.DropCollection("users");
    }

    private BatNotiService BuildService(NotiSettings? notiSettings = null)
    {
        var settings = notiSettings ?? new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            EnableMakerNotification = true,
            FallbackToDepartmentIfMakerNotFound = true,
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
                ["ITL2_INFRA"] = ["dept_infra@test.com"]
            }
        };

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
                DeletedDestructionRefField = "destructionId",
                Users = "users"
            },
            Connection = new ConnectionSettings { ServerSelectionTimeoutSeconds = 3 }
        });

        return new BatNotiService(
            new DestructionsRepository(_client, mongoOptions),
            new FailedNotificationRepository(_client, mongoOptions),
            _sender,
            Options.Create(settings),
            Options.Create(new MessagesOptions()),
            NullLogger<BatNotiService>.Instance,
            new DailyDigestTemplate(Options.Create(new MessagesOptions())),
            new BatchSummaryRenderer(
                Options.Create(new MessagesOptions()),
                Options.Create(settings)),
            _db,
            mongoOptions);
    }

    [Fact]
    public async Task RunAsync_MakerNotification_ResolvesByUsernameAndFullName_WithDepartmentFallback()
    {
        // 1. Seed users in test DB
        await _users.InsertManyAsync(new[]
        {
            new BsonDocument
            {
                ["username"] = "maker01",
                ["fullName"] = "Maker Somchai",
                ["email"] = "somchai@company.com",
                ["departmentCode"] = "ITL2_INFRA",
                ["isActive"] = true
            },
            new BsonDocument
            {
                ["username"] = "maker02",
                ["fullName"] = "Maker Somsak",
                ["email"] = "somsak@company.com",
                ["departmentCode"] = "ITL2_INFRA",
                ["isActive"] = true
            },
            new BsonDocument
            {
                ["username"] = "maker03_inactive",
                ["fullName"] = "Maker Inactive",
                ["email"] = "inactive@company.com",
                ["departmentCode"] = "ITL2_INFRA",
                ["isActive"] = false // ลาออกแล้ว
            }
        });

        var now = DateTime.UtcNow;

        // 2. Seed destructions
        // Doc 1 & 2: maker01 (ควรถูกรวมใน digest ฉบับเดียว ส่งหา somchai@company.com)
        _destructions.InsertOne(CreateDestruction("Doc 1", "ITL2_INFRA", "maker01", "Maker Somchai", now));
        _destructions.InsertOne(CreateDestruction("Doc 2", "ITL2_INFRA", "maker01", "Maker Somchai", now));

        // Doc 3: makerCode ไม่ตรง แต่ makerName ตรงกับ Maker Somsak -> ส่งหา somsak@company.com
        _destructions.InsertOne(CreateDestruction("Doc 3", "ITL2_INFRA", "unknown_code", "Maker Somsak", now));

        // Doc 4: maker03_inactive (ลาออกแล้ว) -> Fallback ไปที่ dept_infra@test.com
        _destructions.InsertOne(CreateDestruction("Doc 4", "ITL2_INFRA", "maker03_inactive", "Maker Inactive", now));

        var service = BuildService();

        // 3. Act
        await service.RunAsync(CancellationToken.None);

        // 4. Assert
        // ต้องส่งออก 3 ฉบับ (somchai, somsak, และ fallback dept_infra)
        Assert.Equal(3, _sender.SentMessages.Count);

        // ฉบับที่ 1: somchai@company.com ต้องมี 2 รายการ
        var somchaiMsg = _sender.SentMessages.FirstOrDefault(m => m.To == "somchai@company.com");
        Assert.NotNull(somchaiMsg);
        Assert.Equal("somchai@company.com", somchaiMsg.To);
        Assert.Contains("2 รายการ", somchaiMsg.Subject);
        Assert.Contains("Maker Somchai", somchaiMsg.Subject);

        // ฉบับที่ 2: somsak@company.com ต้องมี 1 รายการ
        var somsakMsg = _sender.SentMessages.FirstOrDefault(m => m.To == "somsak@company.com");
        Assert.NotNull(somsakMsg);
        Assert.Contains("1 รายการ", somsakMsg.Subject);
        Assert.Contains("Maker Somsak", somsakMsg.Subject);

        // ฉบับที่ 3: Fallback เข้า dept_infra@test.com
        var deptMsg = _sender.SentMessages.FirstOrDefault(m => m.To == "dept_infra@test.com");
        Assert.NotNull(deptMsg);
        Assert.Contains("1 รายการ", deptMsg.Subject);
    }

    [Fact]
    public async Task RunAsync_MakerNotificationDisabled_GroupsByDepartmentOnly()
    {
        await _users.InsertOneAsync(new BsonDocument
        {
            ["username"] = "maker01",
            ["fullName"] = "Maker Somchai",
            ["email"] = "somchai@company.com",
            ["departmentCode"] = "ITL2_INFRA",
            ["isActive"] = true
        });

        var now = DateTime.UtcNow;
        _destructions.InsertOne(CreateDestruction("Doc 1", "ITL2_INFRA", "maker01", "Maker Somchai", now));
        _destructions.InsertOne(CreateDestruction("Doc 2", "ITL2_INFRA", "maker02", "Maker Somsak", now));

        var settings = new NotiSettings
        {
            CronExpression = "0/30 * * * * ?",
            BeforeExpireDays = 15,
            TimeZoneId = "Asia/Bangkok",
            EnableMakerNotification = false, // ปิด Maker notification
            DestroyedStatuses = [],
            DepartmentRecipients = new Dictionary<string, List<string>>
            {
                ["ITL2_INFRA"] = ["dept_infra@test.com"]
            },
            Polly = new PollySettings { RetryCount = 1, RetryDelaySeconds = 1, BackoffType = "Exponential" },
            Quartz = new QuartzSettings { TriggerIdentity = "test" }
        };

        var service = BuildService(settings);

        await service.RunAsync(CancellationToken.None);

        // เมื่อปิด Maker notification ต้องส่งแค่ 1 ฉบับรวมทั้งแผนกไปยัง dept_infra@test.com
        Assert.Single(_sender.SentMessages);
        var msg = _sender.SentMessages[0];
        Assert.Equal("dept_infra@test.com", msg.To);
        Assert.Contains("2 รายการ", msg.Subject);
    }

    private static DataDestruction CreateDestruction(
        string docName,
        string dept,
        string makerCode,
        string makerName,
        DateTime now)
    {
        return new DataDestruction
        {
            Id = ObjectId.GenerateNewId(),
            DocumentName = docName,
            Department = dept,
            MakerCode = makerCode,
            MakerName = makerName,
            ExpireDate = now.AddDays(5),
            Status = "DS01",
            NotificationSchedules = new List<NotificationSchedule>
            {
                new()
                {
                    NotificationDate = now.AddHours(-1),
                    OffsetDays = -5,
                    IsSent = false,
                    IsProcessing = false
                }
            }
        };
    }

    private sealed class FakeSender : INotificationSender
    {
        public string Channel => "fake";
        public List<NotificationMessage> SentMessages { get; } = [];

        public Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken ct)
        {
            SentMessages.Add(message);
            return Task.FromResult(NotificationSendResult.Ok());
        }

        public Task<IReadOnlyList<NotificationSendResult>> SendBatchAsync(
            IReadOnlyList<NotificationMessage> messages, CancellationToken ct)
        {
            SentMessages.AddRange(messages);
            var results = messages.Select(_ => NotificationSendResult.Ok()).ToList();
            return Task.FromResult<IReadOnlyList<NotificationSendResult>>(results);
        }
    }
}
