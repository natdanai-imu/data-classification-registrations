using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models;

/// Active Session entity เก็บใน MongoDB collection "user_sessions"
/// user = active session (เมื่อ SingleSessionPerUser = true)
public class UserSession
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("sessionId")]
    public required string SessionId { get; set; }

    [BsonElement("userId")]
    public required string UserId { get; set; }

    [BsonElement("username")]
    public required string Username { get; set; }

    [BsonElement("refreshToken")]
    public required string RefreshToken { get; set; }

    [BsonElement("loginTime")]
    public DateTime LoginTime { get; set; } = DateTime.UtcNow;

    [BsonElement("lastActivity")]
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;

    [BsonElement("expireTime")]
    public DateTime ExpireTime { get; set; }

    [BsonElement("browser")]
    public string? Browser { get; set; }

    [BsonElement("device")]
    public string? Device { get; set; }

    [BsonElement("ip")]
    public string? IP { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; } = true;
}
