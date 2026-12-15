using System.Text.Json.Serialization;

namespace api.Dtos.Auth;

/// Request body สำหรับ POST /api/auth/login
public class LoginRequest
{
    [JsonPropertyName("username")]
    public required string Username { get; set; }

    [JsonPropertyName("password")]
    public required string Password { get; set; }
}

/// Response body สำหรับ POST /api/auth/login
public class LoginResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("expires_in")]
    public long ExpiresIn { get; set; }

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";

    [JsonPropertyName("user")]
    public UserProfile User { get; set; } = new();
}

/// Request body สำหรับ POST /api/auth/refresh
public class RefreshRequest
{
    [JsonPropertyName("refresh_token")]
    public required string RefreshToken { get; set; }
}

/// Response body สำหรับ POST /api/auth/refresh
public class RefreshResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refresh_token")]
    public string? RefreshToken { get; set; }

    [JsonPropertyName("expires_in")]
    public long ExpiresIn { get; set; }

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";
}

public class UserProfile
{
    [JsonPropertyName("sub")]
    public string Sub { get; set; } = string.Empty;

    [JsonPropertyName("iss")]
    public string Iss { get; set; } = string.Empty;

    [JsonPropertyName("aud")]
    public string Aud { get; set; } = string.Empty;

    [JsonPropertyName("exp")]
    public long Exp { get; set; }

    [JsonPropertyName("iat")]
    public long Iat { get; set; }

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string PermissionId { get; set; } = string.Empty;

    [JsonPropertyName("noEmail")]
    public bool NoEmail { get; set; }

    [JsonPropertyName("departmentCode")]
    public string DepartmentCode { get; set; } = string.Empty;
}

/// Request body สำหรับ POST /api/auth/register สร้างผู้ใช้ใหม่
public class RegisterUserRequest
{
    [JsonPropertyName("username")]
    public required string Username { get; set; }

    [JsonPropertyName("password")]
    public required string Password { get; set; }

    [JsonPropertyName("fullName")]
    public required string FullName { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("permissionId")]
    public required string PermissionId { get; set; }

    [JsonPropertyName("departmentCode")]
    public required string DepartmentCode { get; set; }
}
