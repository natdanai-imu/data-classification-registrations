using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Batch.Noti.Tests;





internal static class MongoTestSetup
{
    private static readonly object Lock = new();
    private static bool _registered;

    public static void EnsureDateTimeUtcSerializer()
    {
        lock (Lock)
        {
            if (_registered) return;
            BsonSerializer.TryRegisterSerializer(
                new DateTimeSerializer(DateTimeKind.Utc, MongoDB.Bson.BsonType.DateTime));
            _registered = true;
        }
    }


    public static bool MongoAvailable()
    {
        try
        {
            var client = new MongoClient("mongodb://localhost:27017/");
            var settings = new MongoClientSettings
            {
                ServerSelectionTimeout = TimeSpan.FromSeconds(2)
            };
            var probe = new MongoClient(settings);
            probe.GetDatabase("admin").RunCommand<MongoDB.Bson.BsonDocument>(
                new MongoDB.Bson.BsonDocument("ping", 1));
            return true;
        }
        catch
        {
            return false;
        }
    }
}
