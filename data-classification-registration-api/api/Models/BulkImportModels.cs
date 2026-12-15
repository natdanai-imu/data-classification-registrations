using System.Collections.Generic;

namespace api.Models
{
    public class BulkImportRequest
    {
        public required string Owner { get; set; }
        public string Department { get; set; } = "";
        public List<FileInfoRequest> Files { get; set; } = new List<FileInfoRequest>(); 
        public int SelectedYear { get; set; }
    }

    public class FileInfoRequest
    {
        public required string FileName { get; set; }
        public required string FileType { get; set; }
        public int RetentionPeriod { get; set; } = 2;
    }

    public class BulkImportResponse
    {
        public required string BatchId { get; set; }
        public required List<UploadTicket> UploadTickets { get; set; } = new List<UploadTicket>();
    }

    public class UploadTicket
    {
        public required string DataId { get; set; }
        public required string FileName { get; set; }
        public required string TargetUploadUrl { get; set; }
    }
}