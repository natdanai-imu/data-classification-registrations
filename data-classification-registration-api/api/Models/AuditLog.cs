using System;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models
{
    [BsonIgnoreExtraElements]
    public class AuditLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? id { get; set; }

        [BsonElement("timestamp")]
        [JsonPropertyName("timestamp")]
        public DateTime timestamp { get; set; }

        [BsonElement("userSystem")]
        [JsonPropertyName("userSystem")]
        public string userSystem { get; set; } = "";

        [BsonElement("actionPerformed")]
        [JsonPropertyName("actionPerformed")]
        public string actionPerformed { get; set; } = "";

        [BsonElement("resourceAsset")]
        [JsonPropertyName("resourceAsset")]
        public string resourceAsset { get; set; } = "";

        [BsonElement("result")]
        [JsonPropertyName("result")]
        public string result { get; set; } = "";

        [BsonElement("severity")]
        [JsonPropertyName("severity")]
        public string severity { get; set; } = "Low";

        [BsonElement("ipLocation")]
        [JsonPropertyName("ipLocation")]
        public string ipLocation { get; set; } = "";

        [BsonElement("notes")]
        [JsonPropertyName("notes")]
        public string? notes { get; set; }
    }
}