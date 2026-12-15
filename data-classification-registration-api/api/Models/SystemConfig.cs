using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models.Entities
{
    public class SystemConfig
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("configKey")]
        public string ConfigKey { get; set; } = string.Empty;

        [BsonElement("configValue")]
        public string ConfigValue { get; set; } = string.Empty;

        [BsonElement("category")]
        public string Category { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;
    }
}