using System;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models.datadestruction
{
    public class DestructionEvidence
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("destructionId")]
        public string? DestructionId { get; set; }

        [BsonElement("fileName")]
        public string? FileName { get; set; }

        [BsonElement("fileData")]
        public byte[]? FileData { get; set; }

        [BsonElement("mimeType")]
        public string? MimeType { get; set; }

        [BsonElement("fileSize")]
        public long FileSize { get; set; }

        [BsonElement("uploadedBy")]
        public string? UploadedBy { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}