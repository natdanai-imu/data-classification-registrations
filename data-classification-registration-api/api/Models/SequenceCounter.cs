using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models
{
    [BsonIgnoreExtraElements]
    public class SequenceCounter
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public required string Id { get; set; } // e.g., "seq_HRPM_"

        [BsonElement("currentValue")]
        public int CurrentValue { get; set; }
    }
}
