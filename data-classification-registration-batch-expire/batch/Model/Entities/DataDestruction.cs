using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace batch.Models.Entities;

[BsonIgnoreExtraElements]
public class DataDestruction
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("registrationId")]
    public ObjectId RegistrationId { get; set; }

    [BsonElement("expireDate")]
    public DateTime ExpireDate { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("validateStatus")]
    public string? ValidateStatus { get; set; }

    [BsonElement("notificationSchedules")]
    public List<NotificationSchedule> NotificationSchedules { get; set; }
        = new();

    [BsonElement("documentName")]
    public string DocumentName { get; set; } = string.Empty;

    [BsonElement("department")]
    public string Department { get; set; } = string.Empty;

    [BsonElement("lineManager")]
    public string? LineManager { get; set; }

    [BsonElement("makerCode")]
    public string? MakerCode { get; set; }

    [BsonElement("makerName")]
    public string MakerName { get; set; } = string.Empty;

    [BsonElement("documentType")]
    public string? DocumentType { get; set; }

    [BsonElement("ropaId")]
    public string? RopaId { get; set; }

    [BsonElement("destructionPeriodHardMonths")]
    public int? DestructionPeriodHardMonths { get; set; }

    [BsonElement("destructionPeriodElecMonths")]
    public int? DestructionPeriodElecMonths { get; set; }

}