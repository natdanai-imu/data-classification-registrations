using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace api.Models
{
    /// Refresh Token entity เก็บใน MongoDB collection "refresh_tokens
    public class RefreshToken
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("token")]
        public required string Token { get; set; }

        [BsonElement("userId")]
        public required string UserId { get; set; }  // ObjectId ของ User

        [BsonElement("username")]
        public required string Username { get; set; }

        [BsonElement("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("isRevoked")]
        public bool IsRevoked { get; set; } = false;
    }
}
