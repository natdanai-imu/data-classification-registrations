using batch.Config;
using MongoDB.Bson;
using Xunit;

namespace batch.Tests;

public class RuntimeConfigValidatorTests
{
    private static BsonDocument Doc(
        string cron = "0/30 * * * * ?",
        Action<BsonDocument>? mutate = null)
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
            ["Polly"] = new BsonDocument
            {
                ["UseJitter"] = true,
                ["BackoffType"] = "Exponential"
            }
        };
        mutate?.Invoke(data);
        return new BsonDocument
        {
            ["_id"] = "BatchSettings",
            ["version"] = 1,
            ["data"] = data
        };
    }

    [Fact]
    public void ValidDoc_NoErrors()
        => Assert.Empty(RuntimeConfigValidator.Validate(Doc()));

    [Fact]
    public void MissingData_ReturnsError()
    {
        var doc = new BsonDocument
        {
            ["_id"] = "BatchSettings",
            ["version"] = 1
        };
        var errors = RuntimeConfigValidator.Validate(doc);
        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains("CronExpression", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void InvalidCron_ReturnsError()
    {
        var errors = RuntimeConfigValidator.Validate(Doc(cron: "not a cron"));
        Assert.Contains(errors, e => e.Contains("CronExpression"));
    }

    [Fact]
    public void MissingCron_ReturnsError()
    {
        var errors = RuntimeConfigValidator.Validate(
            Doc(mutate: d => d.Remove("CronExpression")));
        Assert.Contains(errors, e => e.Contains("CronExpression"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void RetryCountOutOfRange_ReturnsError(int retry)
    {
        var errors = RuntimeConfigValidator.Validate(
            Doc(mutate: d => d["RetryCount"] = retry));
        Assert.Contains(errors, e => e.Contains("RetryCount"));
    }

    [Fact]
    public void BatchInsertSizeTooSmall_ReturnsError()
    {
        var errors = RuntimeConfigValidator.Validate(
            Doc(mutate: d => d["BatchInsertSize"] = 0));
        Assert.Contains(errors, e => e.Contains("BatchInsertSize"));
    }

    [Fact]
    public void MissingStatus_ReturnsError()
    {
        var errors = RuntimeConfigValidator.Validate(
            Doc(mutate: d => d.Remove("DestructionStatus")));
        Assert.Contains(errors, e => e.Contains("DestructionStatus"));
    }

    [Fact]
    public void BadNotificationOffsets_ReturnsError()
    {
        var errors = RuntimeConfigValidator.Validate(
            Doc(mutate: d =>
                ((BsonDocument)d["NotificationSettings"])["NotificationOffsets"]
                    = new BsonArray { "x" }));
        Assert.Contains(errors, e => e.Contains("NotificationOffsets"));
    }
}