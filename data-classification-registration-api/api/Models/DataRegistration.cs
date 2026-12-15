using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;

namespace api.Models
{
    public class DataRegistration
    {
        // === . System & Metadata Fields ===
        [BsonId]
        [BsonIgnoreIfDefault]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("createdAt")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? createdAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? updatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("validateStatus")]
        public required string validateStatus { get; set; } = "MA01";

        [BsonElement("year")]
        public int? year { get; set; }

        [BsonElement("sequenceNumber")]
        public int sequenceNumber { get; set; }

        // === . General Info & Identifiers ===
        [BsonElement("makerName")]
        public required string makerName { get; set; }

        [BsonElement("department")]
        public required string departMent { get; set; }

        [BsonElement("ropaId")]
        public required string ropaId { get; set; }

        [BsonElement("makerCode")]
        public string? makerCode { get; set; }

        [BsonElement("checkerName")]
        public string? checkerName { get; set; }

        [BsonElement("buHeadName")]
        public string? buHeadName { get; set; }

        [BsonElement("documentDate")]
        [BsonDateTimeOptions(Kind = DateTimeKind.Local)]
        public DateTime? documentDate { get; set; } = DateTime.UtcNow;

        // === . Form Details (ข้อ - ) ===
        [BsonElement("documentName")]
        public string documentName { get; set; } = "";

        [BsonElement("documentType")]
        public string? documentType { get; set; }

        [BsonElement("hasCopies")]
        public required string hasCopies { get; set; }

        [BsonElement("dataDescription")]
        public required string dataDescription { get; set; }

        [BsonElement("purPose")]
        public required string purPose { get; set; }

        [BsonElement("classificationLevel")]
        public required string classificationLevel { get; set; }

        [BsonElement("classificationReason")]
        public required string classificationReason { get; set; }

        [BsonElement("dataRole")]
        public required string dataRole { get; set; }

        [BsonElement("associatedOwnerDept")]
        public required string associatedOwnerDept { get; set; } = "-";

        [BsonElement("acquisitionMethod")]
        public required string acquisitionMethod { get; set; }

        [BsonElement("sourceFrom")]
        public required string sourceFrom { get; set; }

        // === . Data Management (ข้อ : Storage, Retention, Access, Disclosure, Destruction) ===
        [BsonElement("storageMethodHardCopy")]
        public string? storageMethodHardCopy { get; set; }

        [BsonElement("storageMethodElectronic")]
        public string? storageMethodElectronic { get; set; }

        [BsonElement("storageLocationHardCopy")]
        public string? storageLocationHardCopy { get; set; }

        [BsonElement("storageLocationElectronic")]
        public string? storageLocationElectronic { get; set; }

        [BsonElement("copyDetailHardCopy")]
        public string? copyDetailHardCopy { get; set; }

        [BsonElement("copyDetailElectronic")]
        public string? copyDetailElectronic { get; set; }

        [BsonElement("storageSystemsCmdb")]
        public required List<string> storageSystemsCmdb { get; set; } = new List<string>();

        [BsonElement("retentionPeriodHardCopy")]
        public int? retentionPeriodHardCopy { get; set; }

        [BsonElement("retentionPeriodElectronic")]
        public int? retentionPeriodElectronic { get; set; }

        [BsonElement("destructionMethodHardCopy")]
        public string? destructionMethodHardCopy { get; set; }

        [BsonElement("destructionMethodElectronic")]
        public string? destructionMethodElectronic { get; set; }

        [BsonElement("destructionPeriodHardMonths")]
        public int? destructionPeriodHardMonths { get; set; }

        [BsonElement("destructionPeriodElecMonths")]
        public int? destructionPeriodElecMonths { get; set; }

        [BsonElement("destrucdateHard")]
        public DateTime? destrucdateHard { get; set; }

        [BsonElement("destrucdateElec")]
        public DateTime? destrucdateElec { get; set; }

        [BsonElement("accessMeasureHardCopy")]
        public string? accessMeasureHardCopy { get; set; }

        [BsonElement("accessMeasureElectronic")]
        public string? accessMeasureElectronic { get; set; }

        [BsonElement("accessLimitHardCopy")]
        public string? accessLimitHardCopy { get; set; }

        [BsonElement("accessLimitElectronic")]
        public string? accessLimitElectronic { get; set; }

        [BsonElement("internalForwardHardCopy")]
        public string? internalForwardHardCopy { get; set; }

        [BsonElement("internalForwardElectronic")]
        public string? internalForwardElectronic { get; set; }

        [BsonElement("isDisclosedExternallyHardCopy")]
        public string? isDisclosedExternallyHardCopy { get; set; }

        [BsonElement("isDisclosedExternallyElectronic")]
        public string? isDisclosedExternallyElectronic { get; set; }

        [BsonElement("externalReceiverName")]
        public string? externalReceiverName { get; set; }

        [BsonElement("disclosurePurpose")]
        public string? disclosurePurpose { get; set; }

        [BsonElement("disclosureChannel")]
        public string? disclosureChannel { get; set; }

        [BsonElement("disclosureEmailSender")]
        public string? disclosureEmailSender { get; set; }

        [BsonElement("remark")]
        public string? remark { get; set; }

        // === . Extra Elements ===
        [BsonExtraElements]
        public Dictionary<string, object>? extraElements { get; set; }
    }
}