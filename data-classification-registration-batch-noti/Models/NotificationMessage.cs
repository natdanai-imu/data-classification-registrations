using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace batch.Models;

public class NotificationMessage
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("to")]
    public string To { get; init; } = "";

    [BsonElement("recipients")]
    public List<string> Recipients { get; init; } = [];

    [BsonElement("subject")]
    public string Subject { get; init; } = "";

    [BsonElement("body")]
    public string Body { get; init; } = "";

    [BsonElement("htmlBody")]
    public string? HtmlBody { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("metadata")]
    public Dictionary<string, object>? Metadata { get; init; }
}
