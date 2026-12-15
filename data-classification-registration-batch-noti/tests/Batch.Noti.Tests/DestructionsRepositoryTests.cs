using batch.Models.Entities;
using batch.Config;
using batch.Repositories;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace Batch.Noti.Tests;





public class DestructionsRepositoryTests : IDisposable
{
    private static readonly string TestDbName =
        $"Data_Classification_Test_Repo_{Guid.NewGuid():N}"[..41];

    private readonly IMongoClient _client;
    private readonly IMongoDatabase _db;
    private readonly DestructionsRepository _repo;

    public DestructionsRepositoryTests()
    {
        MongoTestSetup.EnsureDateTimeUtcSerializer();
        _client = new MongoClient("mongodb://localhost:27017/");
        var options = Options.Create(new MongoDbSettings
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
        _repo = new DestructionsRepository(_client, options);
        _db = _client.GetDatabase(TestDbName);
    }

    public void Dispose()
    {
        _db.DropCollection("destructions");
        _db.DropCollection("failedNotifications");
        _db.DropCollection("notificationSender");
        _db.DropCollection("deleted_destructions");
    }

    private static DataDestruction BuildDoc(
        string status = "Pending",
        params (DateTime notiDate, int offset, bool sent, bool processing)[] schedules) => new()
        {
            Id = ObjectId.GenerateNewId(),
            RegistrationId = ObjectId.GenerateNewId(),
            ExpireDate = DateTime.UtcNow.AddDays(10),
            CreatedDate = DateTime.UtcNow,
            Status = status,
            Department = "ITL2_INFRA",
            DocumentName = "เอกสารทดสอบ",
            MakerName = "Maker",
            MakerCode = "M-1",
            NotificationSchedules = schedules
            .Select(s => new NotificationSchedule
            {
                NotificationDate = s.notiDate,
                OffsetDays = s.offset,
                IsSent = s.sent,
                IsProcessing = s.processing
            })
            .ToList()
        };

    [SkippableFact]
    public async Task GetPendingNotifications_FiltersByScheduleAndStatus()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var past = DateTime.UtcNow.AddDays(-1);


        var claimable = BuildDoc("Pending", (past, -15, false, false));

        var sent = BuildDoc("Pending", (past, -15, true, false));

        var destroyed = BuildDoc("Expired", (past, -15, false, false));

        var future = BuildDoc("Pending", (DateTime.UtcNow.AddDays(5), -15, false, false));

        var collection = _db.GetCollection<DataDestruction>("destructions");
        await collection.InsertManyAsync([claimable, sent, destroyed, future]);

        var result = await _repo.GetPendingNotificationsAsync(
            DateTime.UtcNow, ["Expired", "Overdue"], CancellationToken.None);

        var id = Assert.Single(result);
        Assert.Equal(claimable.Id, id.Id);
    }

    [SkippableFact]
    public async Task MarkScheduleAsProcessing_IsAtomic()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var past = DateTime.UtcNow.AddDays(-1);
        var doc = BuildDoc("Pending", (past, -15, false, false));
        var collection = _db.GetCollection<DataDestruction>("destructions");
        await collection.InsertOneAsync(doc);

        var first = await _repo.MarkScheduleAsProcessingAsync(doc.Id, past, CancellationToken.None);
        var second = await _repo.MarkScheduleAsProcessingAsync(doc.Id, past, CancellationToken.None);

        Assert.True(first);
        Assert.False(second);

        var reloaded = await collection.Find(x => x.Id == doc.Id).FirstAsync();
        var schedule = Assert.Single(reloaded.NotificationSchedules);
        Assert.True(schedule.IsProcessing);
        Assert.False(schedule.IsSent);
    }

    [SkippableFact]
    public async Task MarkScheduleAsProcessing_DuplicateDates_ClaimsExactlyOneElementPerCall()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");





        var past = DateTime.UtcNow.AddDays(-1);
        var doc = BuildDoc("Pending",
            (past, -15, false, false),
            (past, -15, false, false),
            (past, -15, false, false));
        var collection = _db.GetCollection<DataDestruction>("destructions");
        await collection.InsertOneAsync(doc);

        var results = new List<bool>();
        for (var i = 0; i < 3; i++)
            results.Add(await _repo.MarkScheduleAsProcessingAsync(doc.Id, past, CancellationToken.None));


        Assert.All(results, Assert.True);

        var reloaded = await collection.Find(x => x.Id == doc.Id).FirstAsync();
        Assert.Equal(3, reloaded.NotificationSchedules.Count(s => s.IsProcessing));
        Assert.Equal(0, reloaded.NotificationSchedules.Count(s => s.IsSent));


        await _repo.BulkMarkAsSentAsync(
            [(doc.Id, past, DateTime.UtcNow), (doc.Id, past, DateTime.UtcNow)],
            CancellationToken.None);

        var after = await collection.Find(x => x.Id == doc.Id).FirstAsync();
        Assert.Equal(2, after.NotificationSchedules.Count(s => s.IsSent));
        Assert.Equal(1, after.NotificationSchedules.Count(s => s.IsProcessing && !s.IsSent));
    }

    [SkippableFact]
    public async Task BulkMarkAsSent_SetsFlagsAndSentDate()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var past = DateTime.UtcNow.AddDays(-1);
        var doc = BuildDoc("Pending", (past, -15, false, false));
        var collection = _db.GetCollection<DataDestruction>("destructions");
        await collection.InsertOneAsync(doc);
        await _repo.MarkScheduleAsProcessingAsync(doc.Id, past, CancellationToken.None);

        var sentAt = DateTime.UtcNow;
        await _repo.BulkMarkAsSentAsync(
            [(doc.Id, past, sentAt)], CancellationToken.None);

        var reloaded = await collection.Find(x => x.Id == doc.Id).FirstAsync();
        var schedule = Assert.Single(reloaded.NotificationSchedules);
        Assert.True(schedule.IsSent);
        Assert.False(schedule.IsProcessing);
        Assert.NotNull(schedule.SentDate);
    }

    [SkippableFact]
    public async Task BulkRevertProcessing_ResetsFlag()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var past = DateTime.UtcNow.AddDays(-1);
        var doc = BuildDoc("Pending", (past, -15, false, false));
        var collection = _db.GetCollection<DataDestruction>("destructions");
        await collection.InsertOneAsync(doc);
        await _repo.MarkScheduleAsProcessingAsync(doc.Id, past, CancellationToken.None);

        await _repo.BulkRevertProcessingAsync(
            [(doc.Id, past)], CancellationToken.None);

        var reloaded = await collection.Find(x => x.Id == doc.Id).FirstAsync();
        var schedule = Assert.Single(reloaded.NotificationSchedules);
        Assert.False(schedule.IsProcessing);
        Assert.False(schedule.IsSent);
    }

    [SkippableFact]
    public async Task GetDestroyedIdsAsync_ReturnsRefIds_FromDeletedCollection()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var kept = BuildDoc("Pending", (DateTime.UtcNow.AddDays(-1), -15, false, false));
        var destroyed = BuildDoc("Pending", (DateTime.UtcNow.AddDays(-1), -15, false, false));

        var destColl = _db.GetCollection<DataDestruction>("destructions");
        await destColl.InsertOneAsync(kept);
        await destColl.InsertOneAsync(destroyed);

        // ทีมเขียนลง deleted_destructions โดยใส่ฟิลด์ destructionId (string)
        // ที่ชี้กลับไปหา destructions._id (ObjectId) ของรายการที่ทำลายแล้ว
        var deletedColl = _db.GetCollection<BsonDocument>("deleted_destructions");
        await deletedColl.InsertOneAsync(new BsonDocument
        {
            ["_id"] = ObjectId.GenerateNewId(),
            ["destructionId"] = destroyed.Id.ToString()   // string ชี้กลับไปหา destruction._id
        });

        var ids = await _repo.GetDestroyedIdsAsync(CancellationToken.None);

        Assert.Contains(destroyed.Id, ids);
        Assert.DoesNotContain(kept.Id, ids);
    }

    [SkippableFact]
    public async Task GetPendingNotificationsAsync_ExcludesDestroyed()
    {
        Skip.If(!MongoTestSetup.MongoAvailable(), "MongoDB not running on localhost:27017");

        var kept = BuildDoc("Pending", (DateTime.UtcNow.AddDays(-1), -15, false, false));
        var destroyed = BuildDoc("Pending", (DateTime.UtcNow.AddDays(-1), -15, false, false));

        var destColl = _db.GetCollection<DataDestruction>("destructions");
        await destColl.InsertOneAsync(kept);
        await destColl.InsertOneAsync(destroyed);

        var deletedColl = _db.GetCollection<BsonDocument>("deleted_destructions");
        await deletedColl.InsertOneAsync(new BsonDocument
        {
            ["_id"] = ObjectId.GenerateNewId(),
            ["destructionId"] = destroyed.Id.ToString()   // string ชี้กลับไปหา destruction._id
        });

        var pending = await _repo.GetPendingNotificationsAsync(
            DateTime.UtcNow, [], CancellationToken.None);

        var pendingIds = pending.Select(p => p.Id).ToList();
        Assert.Contains(kept.Id, pendingIds);
        Assert.DoesNotContain(destroyed.Id, pendingIds);
    }
}
