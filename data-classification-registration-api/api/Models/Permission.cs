using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models;

/// Permission Profile entity เก็บใน MongoDB collection "permissions"
/// แต่ละ profile ประกอบด้วย permission keys
public class Permission
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// Permission Profile (e.g., "Admin", "Maker", "Checker")
    [BsonElement("name")]
    public required string Name { get; set; }

    [BsonElement("description")]
    public string Description { get; set; } = string.Empty;

    /// System Permission = ป้องกันการลบ
    [BsonElement("isSystemPermission")]
    public bool IsSystemPermission { get; set; } = false;

    /// Permission Keys Map ของ boolean flags
    [BsonElement("keys")]
    public Dictionary<string, bool> Keys { get; set; } = new();

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
