using MongoDB.Bson.Serialization.Attributes;

namespace batch.Models.Entities;

[BsonIgnoreExtraElements]
public class NotificationSchedule
{
    [BsonElement("notificationDate")]
    public DateTime NotificationDate { get; set; }

    [BsonElement("offsetDays")]
    public int OffsetDays { get; set; }

    [BsonElement("isSent")]
    public bool IsSent { get; set; }

    [BsonElement("sentDate")]
    public DateTime? SentDate { get; set; }

    [BsonElement("isProcessing")]
    public bool IsProcessing { get; set; }
}
