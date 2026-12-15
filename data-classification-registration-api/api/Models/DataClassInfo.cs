using System;
using System.Collections.Generic;

namespace api.Models
{
    public class DataClassInfo
    {
        // === . System & Metadata Fields ===
        public string id { get; set; } = string.Empty;
        public DateTime? createdAt { get; set; }
        public DateTime? updatedAt { get; set; }
        public string? validateStatus { get; set; }
        public int sequenceNumber { get; set; }
        public int? year { get; set; }

        // === . General Info & Identifiers ===
        public string? makerName { get; set; }
        public string? department { get; set; }
        public string? ropaId { get; set; }
        public string? makerCode { get; set; }
        public string? checkerName { get; set; }
        public string? buHeadName { get; set; }
        public DateTime? documentDate { get; set; }

        // === . Form Details (ข้อ - ) ===
        public string? documentName { get; set; }
        public string? documentType { get; set; }
        public string? hasCopies { get; set; }
        public string? dataDescription { get; set; }
        public string? purpose { get; set; }
        public string? classificationLevel { get; set; }
        public string? classificationReason { get; set; }
        public string? dataRole { get; set; }
        public string? associatedOwnerDept { get; set; }
        public string? acquisitionMethod { get; set; }
        public string? sourceFrom { get; set; }

        // === . Data Management (ข้อ ) ===
        public string? storageMethodHardCopy { get; set; }
        public string? storageMethodElectronic { get; set; }
        public string? storageLocationHardCopy { get; set; }
        public string? storageLocationElectronic { get; set; }
        public string? copyDetailHardCopy { get; set; }
        public string? copyDetailElectronic { get; set; }
        public List<string> storageSystemsCmdb { get; set; } = new List<string>();

        public int? retentionPeriodHardCopy { get; set; }
        public int? retentionPeriodElectronic { get; set; }

        public string? destructionMethodHardCopy { get; set; }
        public string? destructionMethodElectronic { get; set; }
        public int? destructionPeriodHardMonths { get; set; }
        public int? destructionPeriodElecMonths { get; set; }

        public DateTime? destrucdateHard { get; set; }
        public DateTime? destrucdateElec { get; set; }

        public string? accessMeasureHardCopy { get; set; }
        public string? accessMeasureElectronic { get; set; }
        public string? accessLimitHardCopy { get; set; }
        public string? accessLimitElectronic { get; set; }

        public string? internalForwardHardCopy { get; set; }
        public string? internalForwardElectronic { get; set; }

        public string? isDisclosedExternallyHardCopy { get; set; }
        public string? isDisclosedExternallyElectronic { get; set; }

        public string? externalReceiverName { get; set; }
        public string? disclosurePurpose { get; set; }
        public string? disclosureChannel { get; set; }
        public string? disclosureEmailSender { get; set; }
    }
}