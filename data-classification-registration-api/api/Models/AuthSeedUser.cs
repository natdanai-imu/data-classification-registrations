using System.Text.Json.Serialization;

namespace api.Dtos.Auth;

public class AuthSeedUser
{
    [JsonPropertyName("username")]
    public required string Username { get; set; }

    [JsonPropertyName("password")]
    public required string Password { get; set; }

    [JsonPropertyName("fullName")]
    public required string FullName { get; set; }

    [JsonPropertyName("role")]
    public required string Role { get; set; }

    [JsonPropertyName("departmentCode")]
    public required string DepartmentCode { get; set; }

    [JsonPropertyName("email")]
    public string Email { get; set; } = "";
}
