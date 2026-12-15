using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("username")]
        public required string Username { get; set; }

        [BsonElement("passwordHash")]
        public required string PasswordHash { get; set; }

        [BsonElement("passwordSalt")]
        public string PasswordSalt { get; set; } = string.Empty;

        [BsonElement("fullName")]
        public required string FullName { get; set; }

        [BsonElement("email")]
        public string? Email { get; set; }

        /// <summary>Foreign key อ้างอิงถึง Role.Name</summary>
        [BsonElement("permissionId")]
        public required string PermissionId { get; set; }

        [BsonElement("departmentCode")]
        public required string DepartmentCode { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        // Login Security

        [BsonElement("loginFailedCount")]
        public int LoginFailedCount { get; set; } = 0;

        [BsonElement("isLocked")]
        public bool IsLocked { get; set; } = false;

        [BsonElement("lockedAt")]
        public DateTime? LockedAt { get; set; }

        /// <summary>Admin username ที่ lock (ถ้า lock โดย Admin)</summary>
        [BsonElement("lockedBy")]
        public string? LockedBy { get; set; }

        [BsonElement("lastFailedLogin")]
        public DateTime? LastFailedLogin { get; set; }

        [BsonElement("lastLoginAt")]
        public DateTime? LastLoginAt { get; set; }

        [BsonElement("passwordChangedAt")]
        public DateTime? PasswordChangedAt { get; set; }

        // Password History

        /// เก็บ hash เท่านั้น ไม่เก็บ plaintext ใช้เมื่อ EnablePasswordHistory=true
        [BsonElement("passwordHistory")]
        public List<string> PasswordHistory { get; set; } = new();

        // Timestamps

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
