using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using api.Helpers;

namespace api.Models
{
    public class DataRegistrationDtos
    {
        // === . Metadata / Request Info ===
        public DateTime? UpdateAt { get; set; }
        public string? UpdateBy { get; set; }

        // === . General Info & Identifiers ===
        [Required(ErrorMessage = "โปรดระบุ หน่วยงาน")]
        public string? DepartMent { get; set; }

        public string? RopaId { get; set; }
        public string? MakerCode { get; set; }
        public string? CheckerName { get; set; }
        public string? BuHeadName { get; set; }

        [Required(ErrorMessage = "โปรดระบุ LoginName")]
        public string? LoginName { get; set; }

        [JsonConverter(typeof(NullableDateTimeConverter))]
        public DateTime? DocumentDate { get; set; }

        // === . Form Details (ข้อ - ) ===
        [Required(ErrorMessage = "โปรดระบุชื่อเอกสาร/ข้อมูล")]
        public string? DocumentName { get; set; }

        [Required(ErrorMessage = "โปรดระบุประเภทเอกสาร/ข้อมูล (Hard Copy, Electronic, Both)")]
        public string? DocumentType { get; set; }

        [Required(ErrorMessage = "อนุญาตการทำสำเนาข้อมูลหรือไม่ (Yes, No)")]
        public string? HasCopies { get; set; }

        [Required(ErrorMessage = "โปรดระบุรายละเอียดของเอกสาร/ข้อมูล")]
        public string? DataDescription { get; set; }

        [Required(ErrorMessage = "โปรดระบุวัตถุประสงค์ (ความจำเป็นในการจัดทำ/ใช้ข้อมูล)")]
        public string? Purpose { get; set; }

        [Required(ErrorMessage = "โปรดระบุการจัดชั้นของเอกสาร/ข้อมูล")]
        public string? ClassificationLevel { get; set; }

        [Required(ErrorMessage = "โปรดระบุเหตุผลในการกำหนดชั้นความลับ")]
        public string? ClassificationReason { get; set; }

        [Required(ErrorMessage = "โปรดระบุบทบาทและความรับผิดชอบ (Data Owner, Data User)")]
        public string? DataRole { get; set; }

        public List<string>? AssociatedOwnerDept { get; set; }

        [Required(ErrorMessage = "โปรดระบุที่มาของข้อมูล")]
        public string? AcquisitionMethod { get; set; }

        public string? SourceFrom { get; set; }

        // === . Data Management (ข้อ ) ===
        public string? StorageMethodHardCopy { get; set; }
        public string? StorageMethodElectronic { get; set; }
        public string? StorageLocationHardCopy { get; set; }
        public string? StorageLocationElectronic { get; set; }
        public string? CopyDetailHardCopy { get; set; }
        public string? CopyDetailElectronic { get; set; }
        public List<string>? StorageSystemsCmdb { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? RetentionPeriodHardCopy { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? RetentionPeriodElectronic { get; set; }

        public string? DestructionMethodHardCopy { get; set; }
        public string? DestructionMethodElectronic { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? DestructionPeriodHardMonths { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? DestructionPeriodElecMonths { get; set; }

        public string? AccessMeasureHardCopy { get; set; }
        public string? AccessMeasureElectronic { get; set; }
        public string? AccessLimitHardCopy { get; set; }
        public string? AccessLimitElectronic { get; set; }

        public string? InternalForwardHardCopy { get; set; }
        public string? InternalForwardElectronic { get; set; }

        [Required(ErrorMessage = "ข้อมูล Hard Copy มีการเปิดเผยภายนอกหรือไม่ (Y/N)")]
        public string? IsDisclosedExternallyHardCopy { get; set; }

        [Required(ErrorMessage = "ข้อมูล Electronic มีการเปิดเผยภายนอกหรือไม่ (Y/N)")]
        public string? IsDisclosedExternallyElectronic { get; set; }

        public string? ExternalReceiverName { get; set; }
        public string? DisclosurePurpose { get; set; }
        public string? DisclosureChannel { get; set; }
        public string? DisclosureEmailSender { get; set; }

        public string? Remark { get; set; }
    }

    public class DataRegistrationUpdateDto
    {
        // === . Identifiers & General Info ===
        public string? Id { get; set; }
        public string? DepartMent { get; set; }
        public string? RopaId { get; set; }
        public string? MakerCode { get; set; }
        public string? CheckerName { get; set; }
        public string? BuHeadName { get; set; }
        public string? LoginName { get; set; }

        [JsonConverter(typeof(NullableDateTimeConverter))]
        public DateTime? DocumentDate { get; set; }

        // === . Form Details (ข้อ - ) ===
        public string? DocumentName { get; set; }
        public string? DocumentType { get; set; }
        public string? HasCopies { get; set; }
        public string? DataDescription { get; set; }
        public string? Purpose { get; set; }
        public string? ClassificationLevel { get; set; }
        public string? ClassificationReason { get; set; }
        public string? DataRole { get; set; }
        public List<string>? AssociatedOwnerDept { get; set; }
        public string? AcquisitionMethod { get; set; }
        public string? SourceFrom { get; set; }

        // === . Data Management (ข้อ ) ===
        public string? StorageMethodHardCopy { get; set; }
        public string? StorageMethodElectronic { get; set; }
        public string? StorageLocationHardCopy { get; set; }
        public string? StorageLocationElectronic { get; set; }
        public string? CopyDetailHardCopy { get; set; }
        public string? CopyDetailElectronic { get; set; }
        public List<string>? StorageSystemsCmdb { get; set; }
        
        [JsonConverter(typeof(NullableIntConverter))]
        public int? RetentionPeriodHardCopy { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? RetentionPeriodElectronic { get; set; }
        
        public string? DestructionMethodHardCopy { get; set; }
        public string? DestructionMethodElectronic { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? DestructionPeriodHardMonths { get; set; }

        [JsonConverter(typeof(NullableIntConverter))]
        public int? DestructionPeriodElecMonths { get; set; }
        
        public string? AccessMeasureHardCopy { get; set; }
        public string? AccessMeasureElectronic { get; set; }
        public string? AccessLimitHardCopy { get; set; }
        public string? AccessLimitElectronic { get; set; }
        
        public string? InternalForwardHardCopy { get; set; }
        public string? InternalForwardElectronic { get; set; }
        
        public string? IsDisclosedExternallyHardCopy { get; set; }
        public string? IsDisclosedExternallyElectronic { get; set; }
        
        public string? ExternalReceiverName { get; set; }
        public string? DisclosurePurpose { get; set; }
        public string? DisclosureChannel { get; set; }
        public string? DisclosureEmailSender { get; set; }

        public string? Remark { get; set; }
    }
}