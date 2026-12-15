using batch.Config;
using MongoDB.Bson;
using Xunit;

namespace batch.Tests;

public class BatchConfigParserTests
{
    [Fact]
    public void FlattenToConfigKeys_ProducesSectionPrefixedKeys()
    {
        var doc = BsonDocument.Parse("""
            { "data": {
                "CronExpression": "0/30 * * * * ?",
                "NotificationSettings": { "NotificationOffsets": [-30, -15] },
                "RetryCount": 3,
                "EnableConsoleUI": true
            }}
            """);

        var keys = BatchConfigParser.FlattenToConfigKeys(doc, "BatchSettings");

        Assert.Equal("0/30 * * * * ?", keys["BatchSettings:CronExpression"]);
        // array → indexed keys (เหมือน JsonConfigurationParser) → Bind<List<int>> ทำงาน
        Assert.Equal("-30", keys["BatchSettings:NotificationSettings:NotificationOffsets:0"]);
        Assert.Equal("-15", keys["BatchSettings:NotificationSettings:NotificationOffsets:1"]);
        Assert.Equal("3", keys["BatchSettings:RetryCount"]);
        Assert.Equal("True", keys["BatchSettings:EnableConsoleUI"]);
    }

    [Fact]
    public void FlattenToConfigKeys_EmptyOrMissingData_ReturnsEmpty()
    {
        var emptyData = BsonDocument.Parse("{ \"data\": {} }");
        var missingData = BsonDocument.Parse("{ \"_id\": \"batchSettings\" }");

        Assert.Empty(BatchConfigParser.FlattenToConfigKeys(emptyData, "BatchSettings"));
        Assert.Empty(BatchConfigParser.FlattenToConfigKeys(missingData, "BatchSettings"));
    }

    [Fact]
    public void FlattenToConfigKeys_IgnoresMetadataFields()
    {
        var doc = BsonDocument.Parse("""
            { "_id": "batchSettings", "version": 3, "updatedAt": "2026-08-07T00:00:00Z",
              "data": { "ApprovedStatus": "BU02" } }
            """);

        var keys = BatchConfigParser.FlattenToConfigKeys(doc, "BatchSettings");

        Assert.Single(keys);
        Assert.Equal("BU02", keys["BatchSettings:ApprovedStatus"]);
    }
}
