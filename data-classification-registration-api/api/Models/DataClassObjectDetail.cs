using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace api.Models
{
    public class DataClassObjectDetail
    {
        // === . System & Metadata Fields ===
        [JsonPropertyName("id")]
        public string id { get; set; } = string.Empty;

        [JsonPropertyName("createdAt")]
        public DateTime? createdAt { get; set; }

        [JsonPropertyName("updatedAt")]
        public DateTime? updatedAt { get; set; }

        [JsonPropertyName("validateStatus")]
        public string? validateStatus { get; set; }

        [JsonPropertyName("sequenceNumber")]
        public int sequenceNumber { get; set; }

        [JsonPropertyName("year")]
        public int? year { get; set; }

        // === . General Info & Identifiers ===
        [JsonPropertyName("makerName")]
        public string? makerName { get; set; }

        [JsonPropertyName("departMent")]
        public string? department { get; set; }

        [JsonPropertyName("ropaId")]
        public string? ropaId { get; set; }

        [JsonPropertyName("makerCode")]
        public string? makerCode { get; set; }

        [JsonPropertyName("checkerName")]
        public string? checkerName { get; set; }

        [JsonPropertyName("buHeadName")]
        public string? buHeadName { get; set; }

        [JsonPropertyName("documentDate")]
        public DateTime? documentDate { get; set; }

        // === . Form Details (ข้อ - ) ===
        [JsonPropertyName("documentName")]
        public string? documentName { get; set; }

        [JsonPropertyName("documentType")]
        public string? documentType { get; set; }

        [JsonPropertyName("hasCopies")]
        public string? hasCopies { get; set; }

        [JsonPropertyName("dataDescription")]
        public string? dataDescription { get; set; }

        [JsonPropertyName("purpose")]
        public string? purpose { get; set; }

        [JsonPropertyName("classificationLevel")]
        public string? classificationLevel { get; set; }

        [JsonPropertyName("classificationReason")]
        public string? classificationReason { get; set; }

        [JsonPropertyName("dataRole")]
        public string? dataRole { get; set; }

        [JsonPropertyName("associatedOwnerDept")]
        public string? associatedOwnerDept { get; set; }

        [JsonPropertyName("acquisitionMethod")]
        public string? acquisitionMethod { get; set; }

        [JsonPropertyName("sourceFrom")]
        public string? sourceFrom { get; set; }

        // === . Data Management (ข้อ ) ===
        [JsonPropertyName("storageMethodHardCopy")]
        public string? storageMethodHardCopy { get; set; }

        [JsonPropertyName("storageMethodElectronic")]
        public string? storageMethodElectronic { get; set; }

        [JsonPropertyName("storageLocationHardCopy")]
        public string? storageLocationHardCopy { get; set; }

        [JsonPropertyName("storageLocationElectronic")]
        public string? storageLocationElectronic { get; set; }

        [JsonPropertyName("copyDetailHardCopy")]
        public string? copyDetailHardCopy { get; set; }

        [JsonPropertyName("copyDetailElectronic")]
        public string? copyDetailElectronic { get; set; }

        [JsonPropertyName("storageSystemsCmdb")]
        public List<string> storageSystemsCmdb { get; set; } = new List<string>();

        [JsonPropertyName("retentionPeriodHardCopy")]
        public int? retentionPeriodHardCopy { get; set; }

        [JsonPropertyName("retentionPeriodElectronic")]
        public int? retentionPeriodElectronic { get; set; }

        [JsonPropertyName("destructionMethodHardCopy")]
        public string? destructionMethodHardCopy { get; set; }

        [JsonPropertyName("destructionMethodElectronic")]
        public string? destructionMethodElectronic { get; set; }

        [JsonPropertyName("destructionPeriodHardMonths")]
        public int? destructionPeriodHardMonths { get; set; }

        [JsonPropertyName("destructionPeriodElecMonths")]
        public int? destructionPeriodElecMonths { get; set; }

        [JsonPropertyName("destrucdateHard")]
        public DateTime? destrucdateHard { get; set; }

        [JsonPropertyName("destrucdateElec")]
        public DateTime? destrucdateElec { get; set; }

        [JsonPropertyName("accessMeasureHardCopy")]
        public string? accessMeasureHardCopy { get; set; }

        [JsonPropertyName("accessMeasureElectronic")]
        public string? accessMeasureElectronic { get; set; }

        [JsonPropertyName("accessLimitHardCopy")]
        public string? accessLimitHardCopy { get; set; }

        [JsonPropertyName("accessLimitElectronic")]
        public string? accessLimitElectronic { get; set; }

        [JsonPropertyName("internalForwardHardCopy")]
        public string? internalForwardHardCopy { get; set; }

        [JsonPropertyName("internalForwardElectronic")]
        public string? internalForwardElectronic { get; set; }

        [JsonPropertyName("isDisclosedExternallyHardCopy")]
        public string? isDisclosedExternallyHardCopy { get; set; }

        [JsonPropertyName("isDisclosedExternallyElectronic")]
        public string? isDisclosedExternallyElectronic { get; set; }

        [JsonPropertyName("externalReceiverName")]
        public string? externalReceiverName { get; set; }

        [JsonPropertyName("disclosurePurpose")]
        public string? disclosurePurpose { get; set; }

        [JsonPropertyName("disclosureChannel")]
        public string? disclosureChannel { get; set; }

        [JsonPropertyName("disclosureEmailSender")]
        public string? disclosureEmailSender { get; set; }

        public string? remark { get; set; }
    }
}