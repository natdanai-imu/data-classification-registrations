using System;

namespace api.Models
{
    public class ActivityLogReportDto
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
}