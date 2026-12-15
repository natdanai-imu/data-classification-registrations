using batch.Config;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace batch.Tests;

public class BatchConfigurationProviderTests
{
    private static BsonDocument Doc(
        int version,
        string cron = "0/30 * * * * ?",
        string approvedStatus = "BU02")
    {
        var data = new BsonDocument
        {
            ["CronExpression"] = cron,
            ["ApprovedStatus"] = approvedStatus,
            ["DestructionStatus"] = "Pending",
            ["ExpiredStatus"] = "Expired",
            ["OverdueStatus"] = "Overdue",
            ["RetryCount"] = 3,
            ["RetryDelaySeconds"] = 2,
            ["BatchInsertSize"] = 5000,
        };
        return new BsonDocument
        {
            ["_id"] = "BatchSettings",
            ["version"] = version,
            ["updatedAt"] = DateTime.UtcNow,
            ["data"] = data
        };
    }

    private static string? Get(BatchConfigurationProvider p, string key)
        => p.TryGet(key, out var v) ? v : null;

    [Fact]
    public void Refresh_LoadsSectionPrefixedKeys_FromMongo()
    {
        var provider = new BatchConfigurationProvider(
            "BatchSettings",
            _ => Doc(version: 1));

        var result = provider.Refresh();

        Assert.Equal(ConfigRefreshResult.Reloaded, result);
        Assert.Equal(1, provider.LastVersion);
        Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
        Assert.Equal("BU02", Get(provider, "BatchSettings:ApprovedStatus"));
    }

    [Fact]
    public void Refresh_SameVersion_ReturnsNoChange_KeepsData()
    {
        var provider = new BatchConfigurationProvider(
            "BatchSettings",
            _ => Doc(version: 1));

        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_VersionBump_ReloadsNewValues()
    {
        BsonDocument stored = Doc(version: 1, cron: "0/30 * * * * ?");
        var provider = new BatchConfigurationProvider("BatchSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 2, cron: "0 * * * * ?");
        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
        Assert.Equal("0 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_MissingDoc_ReturnsMissing_KeepsCurrentData()
    {
        BsonDocument? stored = Doc(version: 1);
        var provider = new BatchConfigurationProvider("BatchSettings", _ => stored);

        provider.Refresh();

        stored = null; // จำลอง doc ถูกลบ / Mongo ยังไม่มี
        Assert.Equal(ConfigRefreshResult.Missing, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_MongoThrows_ReturnsUnreachable_KeepsCurrentData()
    {
        var fail = false;
        var provider = new BatchConfigurationProvider(
            "BatchSettings",
            _ => fail ? throw new IOException("connection refused") : Doc(version: 1));

        provider.Refresh();

        fail = true;
        Assert.Equal(ConfigRefreshResult.Unreachable, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_InvalidConfig_ReturnsInvalid_KeepsOldData()
    {
        BsonDocument stored = Doc(version: 1, cron: "0/30 * * * * ?");
        var provider = new BatchConfigurationProvider("BatchSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 2, cron: "not a cron");
        Assert.Equal(ConfigRefreshResult.Invalid, provider.Refresh());
        Assert.NotEmpty(provider.StatusMessage);
        // ยังเป็นค่า version 1 ที่ valid — ไม่ apply ค่าผิด
        Assert.Equal("0/30 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
        Assert.Equal(1, provider.LastVersion);
    }

    [Fact]
    public void Refresh_SameInvalidVersion_NotLoggedTwice_ReturnsNoChange()
    {
        var provider = new BatchConfigurationProvider(
            "BatchSettings",
            _ => Doc(version: 2, cron: "nope"));

        Assert.Equal(ConfigRefreshResult.Invalid, provider.Refresh());
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
    }

    [Fact]
    public void Refresh_VersionDecrease_Ignored_KeepsCurrent()
    {
        BsonDocument stored = Doc(version: 5);
        var provider = new BatchConfigurationProvider("BatchSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 4); // ห้ามลด version ตาม policy
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
        Assert.Equal(5, provider.LastVersion);
    }

    [Fact]
    public async Task Refresh_ConcurrentCalls_ApplyNewVersionOnce()
    {
        BsonDocument stored = Doc(version: 1);
        var provider = new BatchConfigurationProvider("BatchSettings", _ => stored);
        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh()); // v1

        stored = Doc(version: 2, cron: "0 * * * * ?");

        var results = new ConfigRefreshResult[4];
        var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, results.Length)
            .Select(i => Task.Run(() =>
            {
                start.Wait();
                results[i] = provider.Refresh();
            }))
            .ToArray();
        start.Set();
        await Task.WhenAll(tasks);

        // gate สลับทำให้ v2 apply ครั้งเดียว (Reloaded); ที่เหลือเห็น v2 แล้ว → NoChange
        Assert.Equal(1, results.Count(r => r == ConfigRefreshResult.Reloaded));
        Assert.All(results.Where(r => r != ConfigRefreshResult.Reloaded),
            r => Assert.Equal(ConfigRefreshResult.NoChange, r));
        Assert.Equal(2, provider.LastVersion);
        Assert.Equal("0 * * * * ?", Get(provider, "BatchSettings:CronExpression"));
    }

    [Fact]
    public void Source_Build_ReturnsProvider()
    {
        var source = new BatchConfigurationSource
        {
            Configs = Mock.Of<IMongoCollection<BsonDocument>>(),
            Section = "BatchSettings"
        };

        var provider = source.Build(new ConfigurationBuilder());

        Assert.IsType<BatchConfigurationProvider>(provider);
    }
}