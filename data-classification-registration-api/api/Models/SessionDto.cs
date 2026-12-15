using System.Text.Json.Serialization;

namespace api.Dtos.Auth;

/// DTO สำหรับแสดง session ของผู้ใช้
public class SessionDto
{
    [JsonPropertyName("sessionId")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("loginTime")]
    public DateTime LoginTime { get; set; }

    [JsonPropertyName("lastActivity")]
    public DateTime LastActivity { get; set; }

    [JsonPropertyName("browser")]
    public string? Browser { get; set; }

    [JsonPropertyName("device")]
    public string? Device { get; set; }

    [JsonPropertyName("ip")]
    public string? Ip { get; set; }
}
