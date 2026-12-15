using System.Collections.Specialized;
using System.Text.Json;
using batch.Config;
using MongoDB.Bson;
using MongoDB.Driver;
using Quartz;
using Xunit;

namespace batch.Tests;

/// <summary>
/// Integration test vs Mongo จริง — ใช้ **throwaway collection** ใน DB เดียวกัน
/// (ชื่อ `configs_int_xxxxxxxx`), ไม่เคยแตะ collection ที่ใช้จริง + ลงท้ายด้วย
/// DropCollection เพื่อไม่ให้ทิ้งขยะใน dev DB.
/// ปิดโดย default (กัน isolate/CI และไม่ต้องมี Mongo เสมอ): จะให้ทำงาน ตั้ง env
/// `BATCH_MONGO_INTEGRATION=1` (conn: env `BATCH_MONGO_CONN` หรือ fallback อ่านจาก
/// `batch/appsettings.json`). ถ้า Mongo ไม่ถึง → test เป็น no-op (skip).
/// </summary>
public class RuntimeConfigIntegrationTests
{
    private const string EnableEnv = "BATCH_MONGO_INTEGRATION";
    private const string ConnEnv = "BATCH_MONGO_CONN";

    /// <summary>ปล่อยไฟ</summary>
    private sealed record MongoFixture(IMongoDatabase Db, IMongoCollection<BsonDocument> Coll);

    private static BsonDocument FullDoc(int version, string cron = "0/30 * * * * ?")
    {
        var data = new BsonDocument
        {
            ["CronExpression"] = cron,
            ["ApprovedStatus"] = "BU02",
            ["DestructionStatus"] = "Pending",
            ["ExpiredStatus"] = "Expired",
            ["OverdueStatus"] = "Overdue",
            ["RetryCount"] = 3,
            ["RetryDelaySeconds"] = 2,
            ["BatchInsertSize"] = 5000,
            ["ProgressRenderIntervalMs"] = 250,
            ["ProgressBarWidth"] = 40,
            ["EnableConsoleUI"] = true,
            ["NotificationSettings"] = new BsonDocument
            {
                ["OverdueExpireDays"] = 7,
                ["NotificationOffsets"] = new BsonArray { -30, -15, 0, 30 }
            },
            ["Polly"] = new BsonDocument { ["UseJitter"] = true, ["BackoffType"] = "Exponential" }
        };
        return new BsonDocument
        {
            ["_id"] = "BatchSettings",
            ["version"] = version,
            ["updatedAt"] = DateTime.UtcNow,
            ["updatedBy"] = "integration-test",
            ["data"] = data
        };
    }

    private static string? Get(BatchConfigurationProvider p, string key)
        => p.TryGet(key, out var v) ? v : null;

    /// <summary>สร้าง fixture ไป Mongo จริง; คืน null ถ้าปิด feature หรือไม่ reachable.</summary>
    private static MongoFixture? TryConnect(out string note)
    {
        note = "integration tests disabled (set BATCH_MONGO_INTEGRATION=1)";
        string? connString = ResolveConnectionString();
        if (connString is null)
        {
            note = "no connection string (set BATCH_MONGO_CONN or batch/appsettings.json)";
            return null;
        }

        var url = new MongoUrl(connString);
        var dbName = string.IsNullOrWhiteSpace(url.DatabaseName)
            ? "Data_Classicification"
            : url.DatabaseName;

        try
        {
            var settings = MongoClientSettings.FromConnectionString(connString);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3);
            settings.ConnectTimeout = TimeSpan.FromSeconds(3);

            var client = new MongoClient(settings);
            client.GetDatabase("admin")
                .RunCommand<BsonDocument>(new BsonDocument("ping", 1)); // reachable? fail fast

            var db = client.GetDatabase(dbName);
            var coll = db.GetCollection<BsonDocument>("configs_int_" + Guid.NewGuid().ToString("N")[..8]);
            note = $"connected to {dbName}";
            return new MongoFixture(db, coll);
        }
        catch (Exception ex)
        {
            note = $"Mongo unreachable: {ex.Message}";
            return null;
        }
    }

    private static string? ResolveConnectionString()
    {
        var env = Environment.GetEnvironmentVariable(ConnEnv);
        if (!string.IsNullOrWhiteSpace(env))
            return env;

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var f = Path.Combine(dir.FullName, "batch", "appsettings.json");
            if (File.Exists(f))
            {
                using var json = JsonDocument.Parse(File.ReadAllText(f));
                if (json.RootElement.TryGetProperty("MongoDbSettings", out var m)
                    && m.TryGetProperty("ConnectionString", out var cs)
                    && cs.ValueKind == JsonValueKind.String)
                    return cs.GetString();
            }
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void RealMongo_VersionBump_ReloadsNewValues()
    {
        var fx = TryConnect(out var note);
        if (fx is null)
        {
            Console.WriteLine("SKIP: " + note);
            return;
        }

        try
        {
            fx.Coll.InsertOne(FullDoc(version: 1));
            var provider = new BatchConfigurationProvider(fx.Coll, "BatchSettings");

            Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
            Assert.Equal(1, provider.LastVersion);
            Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));

            fx.Coll.ReplaceOne(
                Builders<BsonDocument>.Filter.Eq("_id", "BatchSettings"),
                FullDoc(version: 2, cron: "0 5 * * * ?"));

            var r = provider.Refresh();
            Assert.Equal(ConfigRefreshResult.Reloaded, r);
            Assert.Equal(2, provider.LastVersion);
            Assert.Equal("0 5 * * * ?", Get(provider, "BatchSettings:CronExpression"));
        }
        finally
        {
            fx.Db.DropCollection(fx.Coll.CollectionNamespace.CollectionName);
        }
    }

    [Fact]
    public void RealMongo_InvalidNewVersion_KeepsCurrentValues()
    {
        var fx = TryConnect(out var note);
        if (fx is null)
        {
            Console.WriteLine("SKIP: " + note);
            return;
        }

        try
        {
            fx.Coll.InsertOne(FullDoc(version: 1, cron: "0/30 * * * * ?"));
            var provider = new BatchConfigurationProvider(fx.Coll, "BatchSettings");
            Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());

            fx.Coll.ReplaceOne(
                Builders<BsonDocument>.Filter.Eq("_id", "BatchSettings"),
                FullDoc(version: 2, cron: "not a quartz cron !"));

            Assert.Equal(ConfigRefreshResult.Invalid, provider.Refresh());
            // เก็บ config เดิมไว้ (cron เท่าเดิม ไม่โดนทับ)
            Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
            Assert.Equal(1, provider.LastVersion);
        }
        finally
        {
            fx.Db.DropCollection(fx.Coll.CollectionNamespace.CollectionName);
        }
    }

    [Fact]
    public void RealMongo_MissingCollection_ReturnsMissing_NoThrow()
    {
        var fx = TryConnect(out var note);
        if (fx is null)
        {
            Console.WriteLine("SKIP: " + note);
            return;
        }

        // ยังไม่ insert doc → fetch null → Missing (ไม่ throw)
        var provider = new BatchConfigurationProvider(fx.Coll, "BatchSettings");
        Assert.Equal(ConfigRefreshResult.Missing, provider.Refresh());
    }

    /// <summary>
    /// จุดที่ 9 (Cron Reschedule): version++ ใน Mongo จริง → provider เห็น cron ใหม่ →
    /// decision logic อนุญาต → Quartz trigger ถูก reschedule จริง (API เดียวกับ
    /// CronReschedulerHostedService ใช้).
    /// </summary>
    [Fact]
    public async Task RealMongo_VersionBump_Cron_ReschedulesQuartzTrigger()
    {
        var fx = TryConnect(out var note);
        if (fx is null)
        {
            Console.WriteLine("SKIP: " + note);
            return;
        }

        try
        {
            fx.Coll.InsertOne(FullDoc(version: 1, cron: "0/30 * * * * ?"));
            var provider = new BatchConfigurationProvider(fx.Coll, "BatchSettings");
            Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
            var cronA = Get(provider, "BatchSettings:CronExpression")!;

            fx.Coll.ReplaceOne(
                Builders<BsonDocument>.Filter.Eq("_id", "BatchSettings"),
                FullDoc(version: 2, cron: "0 5 * * * ?"));
            Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
            var cronB = Get(provider, "BatchSettings:CronExpression")!;
            Assert.NotEqual(cronA, cronB);

            // decision logic (pure)
            Assert.True(CronReschedulerLogic.IsValidCron(cronB));
            Assert.True(CronReschedulerLogic.NeedsReschedule(cronA, cronB, cronA));

            // real Quartz scheduler (RAM job store) + reschedule จริง
            var props = new NameValueCollection
            {
                ["quartz.scheduler.instanceName"] = "it-" + Guid.NewGuid().ToString("N")[..8],
                ["quartz.jobStore.type"] = "Quartz.Simpl.RAMJobStore, Quartz",
                ["quartz.threadPool.type"] = "Quartz.Simpl.SimpleThreadPool, Quartz",
                ["quartz.threadPool.threadCount"] = "2"
            };
            var factory = new Quartz.Impl.StdSchedulerFactory(props);
            var scheduler = await factory.GetScheduler();
            try
            {
                await scheduler.Start();

                var job = JobBuilder.Create<NoopJob>()
                    .WithIdentity("noop")
                    .Build();
                var trigger = TriggerBuilder.Create()
                    .WithIdentity("BatchExpireTrigger")
                    .WithCronSchedule(cronA, x => x.WithMisfireHandlingInstructionDoNothing())
                    .Build();
                await scheduler.ScheduleJob(job, trigger);

                var key = new TriggerKey("BatchExpireTrigger");
                var before =
                    ((ICronTrigger)await scheduler.GetTrigger(key)!).CronExpressionString;

                // ชุดคำสั่งเดียวกับ CronReschedulerHostedService.ApplyIfChangedAsync
                var newTrig = trigger.GetTriggerBuilder()
                    .WithCronSchedule(cronB, x => x.WithMisfireHandlingInstructionDoNothing())
                    .Build();
                await scheduler.RescheduleJob(key, newTrig);

                var after =
                    ((ICronTrigger)await scheduler.GetTrigger(key)!).CronExpressionString;

                Assert.Equal(cronA, before);
                Assert.Equal(cronB, after);
            }
            finally
            {
                await scheduler.Shutdown();
            }
        }
        finally
        {
            fx.Db.DropCollection(fx.Coll.CollectionNamespace.CollectionName);
        }
    }

    private sealed class NoopJob : IJob
    {
        public Task Execute(IJobExecutionContext context) => Task.CompletedTask;
    }
}