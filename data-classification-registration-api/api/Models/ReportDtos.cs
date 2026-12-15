using System;
using System.Collections.Generic;

namespace api.Models
{
    // Activity Log Report DTO (ปรับปรุงให้รองรับคอลัมน์จาก BRD )
    public class ActivityLogItemDto
    {
        public string AssetId { get; set; } = string.Empty;
        public string OldValue { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string User { get; set; } = string.Empty;
        public string Activity { get; set; } = string.Empty;
        public string PageFunction { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Remark { get; set; } = string.Empty;
    }

    // Data Classification Progress Report DTO (BRD )
    public class DataClassProgressRowDto
    {
        public string Date { get; set; } = string.Empty; // ddmmyyyy
        public string L1 { get; set; } = string.Empty;
        public string L2 { get; set; } = string.Empty;
        public string L3 { get; set; } = string.Empty;
        public string L4 { get; set; } = string.Empty;
        public double PercentComplete { get; set; }
        public int TotalCount { get; set; }
        public int ApprovedCount { get; set; }
    }

    public class ProgressGraphPointDto
    {
        public string Department { get; set; } = string.Empty; // L Department Name
        public double PercentComplete { get; set; }
    }

    public class DataClassProgressReportDto
    {
        public List<DataClassProgressRowDto> TableRows { get; set; } = new();
        public List<ProgressGraphPointDto> GraphData { get; set; } = new();
    }

    // Data Destruction Progress Report DTO (BRD )
    public class DataDestructionProgressRowDto
    {
        public string Date { get; set; } = string.Empty;
        public string L1 { get; set; } = string.Empty;
        public string L2 { get; set; } = string.Empty;
        public string L3 { get; set; } = string.Empty;
        public string L4 { get; set; } = string.Empty;
        public double PercentComplete { get; set; }
        public int YesCount { get; set; } // ทำลายแล้ว
        public int NoCount { get; set; }  // ยังไม่ทำลาย
        public int NaCount { get; set; }  // ไม่ระบุ/ไม่เข้าเกณฑ์
        public string Remark { get; set; } = string.Empty;
    }

    public class RatioGraphPointDto
    {
        public string Department { get; set; } = string.Empty;
        public int SumOfYes { get; set; }
        public int SumOfNo { get; set; }
        public int SumOfNa { get; set; }
    }

    public class DataDestructionProgressReportDto
    {
        public List<DataDestructionProgressRowDto> TableRows { get; set; } = new();
        public List<ProgressGraphPointDto> Graph1Data { get; set; } = new(); // Total % Complete per L
        public List<RatioGraphPointDto> Graph2Data { get; set; } = new(); // Yes / No / NA ratio per L
    }

    // Overdue Destruction Report DTO (BRD )
    public class OverdueDestructionReportDto
    {
        public string BU { get; set; } = string.Empty;
        public string AssetId { get; set; } = string.Empty;
        public string DocumentName { get; set; } = string.Empty;
        public string DueMonth { get; set; } = string.Empty;
        public DateTime? DueDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int DaysOverdue { get; set; }
        public string Maker { get; set; } = string.Empty;
        public string Remark { get; set; } = string.Empty;
    }

    // Missing Evidence Report DTO (BRD )
    public class MissingEvidenceReportDto
    {
        public string BU { get; set; } = string.Empty;
        public string AssetId { get; set; } = string.Empty;
        public string DocumentName { get; set; } = string.Empty;
        public DateTime? ActualDestructionDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string EvidenceUploaded { get; set; } = string.Empty; // "No" / "Waiting for upload"
        public string Maker { get; set; } = string.Empty;
        public string Remark { get; set; } = string.Empty;
    }

    // Audit Log Report DTO (BRD )
    public class SecurityAuditLogReportDto
    {
        public DateTime Timestamp { get; set; }
        public string UserSystem { get; set; } = string.Empty;
        public string ActionPerformed { get; set; } = string.Empty;
        public string ResourceAsset { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty; // Low, Medium, High
        public string IpLocation { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }
}
