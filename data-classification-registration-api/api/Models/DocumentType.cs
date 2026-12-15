using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace api.Models
{
    public class DocumentType
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("documentTypeCode")]
        public required string DocumentTypeCode { get; set; } // เช่น GENERAL_DOC

        [BsonElement("documentTypeName")]
        public required string DocumentTypeName { get; set; } // เช่น Customer Authentication Logs

        [BsonElement("expireDay")]
        public int ExpireDay { get; set; } // วันหมดอายุการใช้งานของประเภทเอกสาร

        [BsonElement("status")]
        public string Status { get; set; } = "Active"; // สถานะการใช้งาน (Active / Inactive)

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        [BsonIgnoreIfNull]
        public DateTime? UpdatedAt { get; set; }
    }
}