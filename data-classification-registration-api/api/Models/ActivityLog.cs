using System;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models
{
    [BsonIgnoreExtraElements]
    public class ActivityLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [BsonElement("assetId")]
        [JsonPropertyName("assetId")]
        public string assetId { get; set; } = "";

        [BsonElement("oldValue")]
        [JsonPropertyName("oldValue")]
        public string oldValue { get; set; } = "";

        [BsonElement("newValue")]
        [JsonPropertyName("newValue")]
        public string newValue { get; set; } = "";

        [BsonElement("user")]
        [JsonPropertyName("user")]
        public string user { get; set; } = "System";

        [BsonElement("activity")]
        [JsonPropertyName("activity")]
        public string activity { get; set; } = "";

        [BsonElement("pageFunction")]
        [JsonPropertyName("pageFunction")]
        public string pageFunction { get; set; } = "";

        [BsonElement("result")]
        [JsonPropertyName("result")]
        public string result { get; set; } = "Success";

        [BsonElement("remark")]
        [JsonPropertyName("remark")]
        public string remark { get; set; } = "";

        [BsonElement("timestamp")]
        [JsonPropertyName("timestamp")]
        public DateTime timestamp { get; set; } = DateTime.UtcNow;

        [BsonElement("department")]
        [JsonPropertyName("department")]
        public string? department { get; set; } = null;

        [BsonElement("snapshotData")]
        [JsonIgnore]
        public BsonDocument? snapshotData { get; set; } = null;
    }
}