using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;

namespace api.Models
{
    public class MongoDropdownConfig
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("key")]
        public string? Key { get; set; }

        [BsonElement("value")]
        public List<string>? Value { get; set; }

        [BsonElement("category")]
        public string? Category { get; set; }

        [BsonElement("description")]
        public string? Description { get; set; }
    }
}