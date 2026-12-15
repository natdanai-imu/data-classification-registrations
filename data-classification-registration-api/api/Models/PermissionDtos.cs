using System.Text.Json.Serialization;

namespace api.Models;

public class PermissionResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("isSystemPermission")]
    public bool IsSystemPermission { get; set; }

    [JsonPropertyName("keys")]
    public Dictionary<string, bool> Keys { get; set; } = new();

    [JsonPropertyName("userCount")]
    public long UserCount { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public class CreatePermissionRequest
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("isSystemPermission")]
    public bool IsSystemPermission { get; set; }

    [JsonPropertyName("keys")]
    public Dictionary<string, bool>? Keys { get; set; }
}

public class UpdatePermissionRequest
{
    [JsonPropertyName("keys")]
    public Dictionary<string, bool> Keys { get; set; } = new();
}
