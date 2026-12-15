using System;
using MongoDB.Bson;
using System.Text.Json.Serialization;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models.datadestruction
{
    [BsonIgnoreExtraElements]
    public class DataDestruction
    {
        // === . System & Metadata Fields ===
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("registrationId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? RegistrationId { get; set; }

        [BsonElement("createdAt")]
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("year")]
        public int? Year { get; set; }

        [BsonElement("status")]
        public string? Status { get; set; }

        [BsonElement("validateStatus")]
        public string? ValidateStatus { get; set; }

        // === . General Info & Identifiers ===
        [BsonElement("ropaId")]
        public string? RopaId { get; set; }

        [BsonElement("makerCode")]
        public string? MakerCode { get; set; }

        [BsonElement("department")]
        public string? Department { get; set; }

        [BsonElement("lineManager")]
        public string? LineManager { get; set; }

        [BsonElement("makerName")]
        public string? MakerName { get; set; }

        [BsonElement("checkerName")]
        public string? CheckerName { get; set; }

        [BsonElement("buHeadName")]
        public string? BuHeadName { get; set; }

        // === . Document Details ===
        [BsonElement("documentName")]
        public string? DocumentName { get; set; }

        [BsonElement("documentType")]
        public string? DocumentType { get; set; }

        // === . Destruction Info & Execution ===
        
        [BsonElement("destructionPeriodHardMonths")]
        public int? DestructionPeriodHardMonths { get; set; }

        [BsonElement("destructionPeriodElecMonths")]
        public int? DestructionPeriodElecMonths { get; set; }

        [BsonElement("isExecuted")]
        public string? IsExecuted { get; set; }

        [BsonElement("destructionDate")]
        public DateTime? DestructionDate { get; set; }

        [BsonElement("recordCount")]
        public string? RecordCount { get; set; }

        [BsonElement("destructionMethod")]
        public string? DestructionMethod { get; set; }

        [BsonElement("remark")]
        public string? Remark { get; set; }
    }
}