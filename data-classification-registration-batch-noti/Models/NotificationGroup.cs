namespace batch.Models;





public class NotificationGroup
{
    public string Department { get; set; } = "";
    public List<string> RecipientEmails { get; set; } = [];
    public List<NotificationGroupItem> Items { get; set; } = [];
    public string? MakerName { get; set; }
    public string? MakerCode { get; set; }
    public string? MakerEmail { get; set; }
    public string RecipientType { get; set; } = "Department";
}

public class NotificationGroupItem
{
    public string DocumentName { get; set; } = "";
    public string Department { get; set; } = "";
    public DateTime ExpireDate { get; set; }
    public DateTime NotificationDate { get; set; }
    public int OffsetDays { get; set; }
    public string? DocumentType { get; set; }
    public string? MakerName { get; set; }
    public string? MakerCode { get; set; }
}
