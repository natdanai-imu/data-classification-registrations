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

    [BsonElement("createdDate")]
    public DateTime CreatedDate { get; set; }

    [BsonElement("status")]
    public string Status { get; set; } = string.Empty;

    [BsonElement("notificationSchedules")]
    public List<NotificationSchedule> NotificationSchedules { get; set; } = [];


    [BsonElement("documentName")]
    public string DocumentName { get; set; } = string.Empty;


    [BsonElement("department")]
    public string Department { get; set; } = string.Empty;


    [BsonElement("makerCode")]
    public string? MakerCode { get; set; }


    [BsonElement("makerName")]
    public string MakerName { get; set; } = string.Empty;


    [BsonElement("documentType")]
    public string? DocumentType { get; set; }


    [BsonElement("ropaId")]
    public string? RopaId { get; set; }

    [BsonElement("destructionCycleHardCopy")]
    public string? DestructionCycleHardCopy { get; set; }

    [BsonElement("destructionCycleElectronic")]
    public string? DestructionCycleElectronic { get; set; }
}
