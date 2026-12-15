using batch.Config;
using MongoDB.Bson;
using Xunit;

namespace Batch.Noti.Tests;

public class NotiRuntimeConfigValidatorTests
{
    private static BsonDocument Doc(
        string cron = "0/30 * * * * ?",
        bool includeMessages = true)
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
            },
        };
        if (includeMessages)
        {
            data["Messages"] = new BsonDocument
            {
                ["BatchTerminated"] = "Batch terminated.",
            };
        }

        return new BsonDocument
        {
            ["_id"] = "NotiSettings",
            ["version"] = 1,
            ["data"] = data,
        };
    }

    [Fact]
    public void Validate_ValidDoc_ReturnsEmpty()
    {
        var errors = NotiRuntimeConfigValidator.Validate(Doc("0/30 * * * * ?"));

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_InvalidCron_ReturnsError()
    {
        var errors = NotiRuntimeConfigValidator.Validate(Doc("not a cron"));

        Assert.Contains(errors, e => e.Contains("CronExpression"));
    }

    [Fact]
    public void Validate_MissingMessages_ReturnsError()
    {
        var errors = NotiRuntimeConfigValidator.Validate(
            Doc("0/30 * * * * ?", includeMessages: false));

        Assert.Contains(errors, e => e.Contains("Messages"));
    }

    [Fact]
    public void Validate_MissingData_ReturnsError()
    {
        var doc = new BsonDocument
        {
            ["_id"] = "NotiSettings",
            ["version"] = 1,
        };

        var errors = NotiRuntimeConfigValidator.Validate(doc);

        Assert.Contains(errors, e => e.Contains("data"));
    }

    [Fact]
    public void Validate_OutOfRangeConcurrency_ReturnsError()
    {
        var data = Doc("0/30 * * * * ?");
        data["data"]["NotiSettings"]["ClaimConcurrency"] = 999;

        var errors = NotiRuntimeConfigValidator.Validate(data);

        Assert.Contains(errors, e => e.Contains("ClaimConcurrency"));
    }
}