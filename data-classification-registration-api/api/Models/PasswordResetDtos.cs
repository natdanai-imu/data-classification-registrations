using System.Text.Json.Serialization;
using api.Config;

namespace api.Dtos.Auth;

/// Request: POST /api/auth/forgot-password ขอรีเซ็ตรหัสผ่าน (ใช้อีเมล)
public class ForgotPasswordRequest
{
    [JsonPropertyName("email")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ValRequiredEmail))]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ValInvalidEmail))]
    public required string Email { get; set; }
}

/// Request: POST /api/auth/reset-password ยืนยันรีเซ็ตรหัสผ่าน
public class ResetPasswordRequest
{
    [JsonPropertyName("token")]
    public required string Token { get; set; }

    [JsonPropertyName("newPassword")]
    public required string NewPassword { get; set; }
}

/// Request: POST /api/auth/force-reset-password Admin บังคับรีเซ็ต
public class ForceResetPasswordRequest
{
    [JsonPropertyName("userId")]
    public required string UserId { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }

    [JsonPropertyName("newPassword")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.ValRequiredNewPassword))]
    [System.ComponentModel.DataAnnotations.MinLength(8)]
    public required string NewPassword { get; set; }
}

/// Request: POST /api/auth2/reset-by-username รีเซ็ตรหัสผ่านโดยตรง (กรอก username + รหัสใหม่)
/// ไม่ต้องใช้ token/อีเมล และไม่ส่งอีเมลใดๆ — ใช้สำหรับหน้า forgot-password ฝั่งเว็บ
public class ResetByUsernameRequest
{
    [JsonPropertyName("username")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "กรุณากรอกชื่อผู้ใช้")]
    public required string Username { get; set; }

    [JsonPropertyName("newPassword")]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "กรุณากรอกรหัสผ่านใหม่")]
    [System.ComponentModel.DataAnnotations.MinLength(8, ErrorMessage = "รหัสผ่านต้องมีอย่างน้อย 8 ตัวอักษร")]
    public required string NewPassword { get; set; }
}

/// Response: ส่ง Reset Token กลับ (production ส่งทาง Email เท่านั้น)
public class ResetTokenResponse
{
    [JsonPropertyName("token")]
    public string Token { get; set; } = string.Empty;

    [JsonPropertyName("debugResetToken")]
    public string? DebugResetToken { get; set; }

    [JsonPropertyName("expiresAt")]
    public DateTime ExpiresAt { get; set; }

    [JsonPropertyName("expiresInMinutes")]
    public int ExpiresInMinutes { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
