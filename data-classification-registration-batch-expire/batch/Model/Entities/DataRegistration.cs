using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace batch.Models.Entities;

[BsonIgnoreExtraElements]
public class DataRegistration
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("validateStatus")]
    public string ValidateStatus { get; set; } = string.Empty;

    [BsonElement("documentDate")]
    public DateTime DocumentDate { get; set; }

    [BsonElement("retentionPeriodHardCopy")]
    public int RetentionPeriodHardCopy { get; set; }

    [BsonElement("retentionPeriodElectronic")]
    public int RetentionPeriodElectronic { get; set; }

    [BsonElement("documentName")]
    public string DocumentName { get; set; } = string.Empty;

    [BsonElement("makerName")]
    public string MakerName { get; set; } = string.Empty;


    [BsonElement("department")]
    public string Department { get; set; } = string.Empty;

    [BsonElement("makerCode")]
    public string? MakerCode { get; set; }

    [BsonElement("documentType")]
    public string? DocumentType { get; set; }

    [BsonElement("ropaId")]
    public string? RopaId { get; set; }

    [BsonElement("destructionPeriodHardMonths")]
    public int? DestructionPeriodHardMonths { get; set; }

    [BsonElement("destructionPeriodElecMonths")]
    public int? DestructionPeriodElecMonths  { get; set; }
}