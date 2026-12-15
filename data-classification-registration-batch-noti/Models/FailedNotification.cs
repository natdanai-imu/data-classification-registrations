using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace batch.Models;

public class FailedNotification
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("destructionId")]
    public ObjectId DestructionId { get; set; }

    [BsonElement("notificationDate")]
    public DateTime NotificationDate { get; set; }

    [BsonElement("errorMessage")]
    public string ErrorMessage { get; set; } = "";

    [BsonElement("errorStackTrace")]
    public string? ErrorStackTrace { get; set; }

    [BsonElement("failedAt")]
    public DateTime FailedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("isReviewed")]
    public bool IsReviewed { get; set; } = false;

    [BsonElement("documentName")]
    public string? DocumentName { get; set; }

    [BsonElement("department")]
    public string? Department { get; set; }
}
