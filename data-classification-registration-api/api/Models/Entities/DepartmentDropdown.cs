using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models.Entities
{
    [BsonIgnoreExtraElements]
    public class DepartmentDropdown
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("level")]
        public string? Level { get; set; }

        [BsonElement("code")]
        public string? DepartmentCode { get; set; }

        [BsonElement("name")]
        public string? DepartmentNameTh { get; set; }

        [BsonElement("headCode")]
        public string? HeadCode { get; set; }
        [BsonElement("assetPrefix")]
        public string? AssetPrefix { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; }
    }
}