using System;
using System.Collections.Generic;

namespace api.Models
{
    public class CreateDestructionDto
    {
        public string? id { get; set; }
        public string? registrationId { get; set; }
        public string? status { get; set; }
        public string? validateStatus { get; set; }
        public DateTime? createdAt { get; set; }
        public DateTime? updatedAt { get; set; }

        public string? documentName { get; set; }
        public string? documentType { get; set; }
        public string? ropaId { get; set; }
        public string? makerCode { get; set; }
        public string? department { get; set; }
        public string? lineManager { get; set; }
        
        public int? destructionPeriodHardMonths { get; set; }
        public int? destructionPeriodElecMonths { get; set; }

        public required string isExecuted { get; set; }
        public DateTime? destructionDate { get; set; }
        public required string recordCount { get; set; }
        public required string destructionMethod { get; set; }
        public required string makerName { get; set; }
        public required string checkerName { get; set; }
        public required string buHeadName { get; set; }
        public required string remark { get; set; }
        public List<FileBase64Dto>? evidenceFiles { get; set; }
    }

    public class FileBase64Dto
    {
        public string fileName { get; set; } = string.Empty;
        public string base64Content { get; set; } = string.Empty;
        public string mimeType { get; set; } = string.Empty;
        public long fileSize { get; set; }
    }
}