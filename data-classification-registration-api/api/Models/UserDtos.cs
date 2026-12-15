using System.Text.Json.Serialization;

namespace api.Models;

public class UserResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("fullName")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("permissionId")]
    public string PermissionId { get; set; } = string.Empty;

    [JsonPropertyName("departmentCode")]
    public string DepartmentCode { get; set; } = string.Empty;

    [JsonPropertyName("isActive")]
    public bool IsActive { get; set; }

    [JsonPropertyName("loginFailedCount")]
    public int LoginFailedCount { get; set; }

    [JsonPropertyName("isLocked")]
    public bool IsLocked { get; set; }

    [JsonPropertyName("lockedAt")]
    public DateTime? LockedAt { get; set; }

    [JsonPropertyName("lockedBy")]
    public string? LockedBy { get; set; }

    [JsonPropertyName("lastFailedLogin")]
    public DateTime? LastFailedLogin { get; set; }

    [JsonPropertyName("lastLoginAt")]
    public DateTime? LastLoginAt { get; set; }

    [JsonPropertyName("passwordChangedAt")]
    public DateTime? PasswordChangedAt { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; set; }
}

public class CreateUserRequest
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

public class UpdateUserRequest
{
    [JsonPropertyName("fullName")]
    public string? FullName { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("departmentCode")]
    public string? DepartmentCode { get; set; }

    [JsonPropertyName("isActive")]
    public bool? IsActive { get; set; }
}

public class UpdateUserPermissionRequest
{
    [JsonPropertyName("permissionId")]
    public required string PermissionId { get; set; }
}

public class UpdateUserStatusRequest
{
    [JsonPropertyName("isActive")]
    public required bool IsActive { get; set; }
}
