using batch.Config;
using Microsoft.Extensions.Configuration;
using MongoDB.Bson;
using Xunit;

namespace Batch.Noti.Tests;

public class NotiConfigurationProviderTests
{
    private static BsonDocument Doc(
        int version,
        string cron = "0/30 * * * * ?")
    {
        var data = new BsonDocument
        {
            ["NotiSettings"] = new BsonDocument
            {
                ["CronExpression"] = cron,
                ["TimeZoneId"] = "Asia/Bangkok",
                ["WindowsTimeZoneId"] = "SE Asia Standard Time",
            },
            ["Messages"] = new BsonDocument
            {
                ["BatchTerminated"] = "Batch terminated.",
            },
        };
        return new BsonDocument
        {
            ["_id"] = "NotiSettings",
            ["version"] = version,
            ["updatedAt"] = DateTime.UtcNow,
            ["data"] = data
        };
    }

    private static string? Get(NotiConfigurationProvider p, string key)
        => p.TryGet(key, out var v) ? v : null;

    [Fact]
    public void Refresh_LoadsSectionPrefixedKeys_FromMongo()
    {
        var provider = new NotiConfigurationProvider(
            "NotiSettings",
            _ => Doc(version: 1));

        var result = provider.Refresh();

        Assert.Equal(ConfigRefreshResult.Reloaded, result);
        Assert.Equal(1, provider.LastVersion);
        Assert.Equal("0/30 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
        Assert.Equal("Asia/Bangkok", Get(provider, "NotiSettings:TimeZoneId"));
    }

    [Fact]
    public void Refresh_SameVersion_ReturnsNoChange_KeepsData()
    {
        var provider = new NotiConfigurationProvider(
            "NotiSettings",
            _ => Doc(version: 1));

        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_VersionBump_ReloadsNewValues()
    {
        BsonDocument stored = Doc(version: 1, cron: "0/30 * * * * ?");
        var provider = new NotiConfigurationProvider("NotiSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 2, cron: "0 * * * * ?");
        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());
        Assert.Equal("0 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_MissingDoc_ReturnsMissing_KeepsCurrentData()
    {
        BsonDocument? stored = Doc(version: 1);
        var provider = new NotiConfigurationProvider("NotiSettings", _ => stored);

        provider.Refresh();

        stored = null;
        Assert.Equal(ConfigRefreshResult.Missing, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_MongoThrows_ReturnsUnreachable_KeepsCurrentData()
    {
        var fail = false;
        var provider = new NotiConfigurationProvider(
            "NotiSettings",
            _ => fail ? throw new IOException("connection refused") : Doc(version: 1));

        provider.Refresh();

        fail = true;
        Assert.Equal(ConfigRefreshResult.Unreachable, provider.Refresh());
        Assert.Equal("0/30 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
    }

    [Fact]
    public void Refresh_InvalidConfig_ReturnsInvalid_KeepsOldData()
    {
        BsonDocument stored = Doc(version: 1, cron: "0/30 * * * * ?");
        var provider = new NotiConfigurationProvider("NotiSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 2, cron: "not a cron");
        Assert.Equal(ConfigRefreshResult.Invalid, provider.Refresh());
        Assert.NotEmpty(provider.StatusMessage);

        Assert.Equal("0/30 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
        Assert.Equal(1, provider.LastVersion);
    }

    [Fact]
    public void Refresh_SameInvalidVersion_NotLoggedTwice_ReturnsNoChange()
    {
        var provider = new NotiConfigurationProvider(
            "NotiSettings",
            _ => Doc(version: 2, cron: "nope"));

        Assert.Equal(ConfigRefreshResult.Invalid, provider.Refresh());
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
    }

    [Fact]
    public void Refresh_VersionDecrease_Ignored_KeepsCurrent()
    {
        BsonDocument stored = Doc(version: 5);
        var provider = new NotiConfigurationProvider("NotiSettings", _ => stored);

        provider.Refresh();

        stored = Doc(version: 4);
        Assert.Equal(ConfigRefreshResult.NoChange, provider.Refresh());
        Assert.Equal(5, provider.LastVersion);
    }

    [Fact]
    public async Task Refresh_ConcurrentCalls_ApplyNewVersionOnce()
    {
        BsonDocument stored = Doc(version: 1);
        var provider = new NotiConfigurationProvider("NotiSettings", _ => stored);
        Assert.Equal(ConfigRefreshResult.Reloaded, provider.Refresh());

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


        Assert.Equal(1, results.Count(r => r == ConfigRefreshResult.Reloaded));
        Assert.All(results.Where(r => r != ConfigRefreshResult.Reloaded),
            r => Assert.Equal(ConfigRefreshResult.NoChange, r));
        Assert.Equal(2, provider.LastVersion);
        Assert.Equal("0 * * * * ?", Get(provider, "NotiSettings:CronExpression"));
    }

    [Fact]
    public void Source_Build_WithProvider_ReturnsSameInstance()
    {
        var provider = new NotiConfigurationProvider(
            "NotiSettings",
            _ => Doc(version: 1));
        var source = new NotiConfigurationSource
        {
            Configs = null!,
            Section = "NotiSettings",
            Provider = provider
        };

        var built = source.Build(new ConfigurationBuilder());

        Assert.Same(provider, built);
    }
}