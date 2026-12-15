using batch.Config;
using MongoDB.Bson;
using Xunit;

namespace Batch.Noti.Tests;





public class NotiConfigParserTests
{
    private static BsonDocument Doc(int version, string cron = "0 0 8 * * ?")
    {
        var data = new BsonDocument
        {
            ["NotiSettings"] = new BsonDocument
            {
                ["CronExpression"] = cron,
                ["BeforeExpireDays"] = 30,
                ["ClaimConcurrency"] = 4,
                ["ProgressRenderIntervalMs"] = 250,
                ["ProgressBarWidth"] = 120,
                ["TimeZoneId"] = "Asia/Bangkok",
                ["WindowsTimeZoneId"] = "SE Asia Standard Time",
                ["Polly"] = new BsonDocument
                {
                    ["RetryCount"] = 3,
                    ["RetryDelaySeconds"] = 5,
                },
                ["Quartz"] = new BsonDocument
                {
                    ["TriggerIdentity"] = "noti-trigger",
                },
            },
            ["Messages"] = new BsonDocument
            {
                ["ConfigReloaded"] = "Runtime config reloaded from Mongo (version {Version}).",
            },
        };

        return new BsonDocument
        {
            ["_id"] = "NotiSettings",
            ["version"] = version,
            ["data"] = data,
        };
    }

    [Fact]
        public void Flatten_EmptyPrefix_KeepsSectionNamesAsKeys()
        {
            var doc = Doc(1);
            var keys = NotiConfigParser.FlattenToConfigKeys(doc, string.Empty);


            Assert.Equal(
                "0 0 8 * * ?",
                keys["NotiSettings:CronExpression"]);
            Assert.Equal(
                "Asia/Bangkok",
                keys["NotiSettings:TimeZoneId"]);
            Assert.Equal(
                "3",
                keys["NotiSettings:Polly:RetryCount"]);
        }

        [Fact]
        public void EmptySectionPrefix_FlattensToRootSections()
        {
            var doc = Doc(2);
            var keys = NotiConfigParser.FlattenToConfigKeys(doc, string.Empty);


            Assert.True(keys.ContainsKey("NotiSettings:CronExpression"));
            Assert.True(keys.ContainsKey("Messages:ConfigReloaded"));
        }
}