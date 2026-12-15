namespace api.Config;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public JwtOptions Jwt { get; set; } = new();
    public LoginSecurityOptions LoginSecurity { get; set; } = new();
    public PasswordPolicyOptions PasswordPolicy { get; set; } = new();
    public UsernamePolicyOptions UsernamePolicy { get; set; } = new();
    public SessionPolicyOptions SessionPolicy { get; set; } = new();
    public PasswordResetOptions PasswordReset { get; set; } = new();
    public RateLimitingOptions RateLimiting { get; set; } = new();
    public TokenCleanupOptions TokenCleanup { get; set; } = new();
    public TrustedProxiesOptions TrustedProxies { get; set; } = new();
    public HttpsOptions Https { get; set; } = new();
    public CorsOptions Cors { get; set; } = new();
    public CollectionNamesOptions CollectionNames { get; set; } = new();
    public AuditOptions Audit { get; set; } = new();
    public MessagesOptions Messages { get; set; } = new();
    public List<string> SuperAdminRoles { get; set; } = new();
    public List<string> PermissionKeys { get; set; } = new();
}

public sealed class JwtOptions
{
    // SecretKey มาจาก ENV/user-secrets เท่านั้น ไม่มี default value ในนี้โดยเจตนา
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "DCRSystem";
    public string Audience { get; set; } = "DCRClient";

    /// Source of truth เดียวสำหรับอายุ access token
    public int AccessTokenExpiryMinutes { get; set; } = 120;
    public int RefreshTokenExpiryDays { get; set; } = 7;
    public int ClockSkewSeconds { get; set; } = 0;

    /// Algorithm สำหรับ signing JWT (ค่าเริ่มต้น: HmacSha, รองรับ: RS, ES)
    public string Algorithm { get; set; } = "HmacSha256";

    /// Token type prefix (Bearer, DPoP ฯลฯ)
    public string TokenType { get; set; } = "Bearer";

    /// ความยาวขั้นต่ำของ SecretKey (Bytes) ใช้ใน AuthOptionsValidator
    public int MinSecretKeyLength { get; set; } = 32;
}

public sealed class LoginSecurityOptions
{
    public int MaxLoginAttempts { get; set; } = 5;
    public int LockDurationMinutes { get; set; } = 15;
    public bool AutoUnlockEnabled { get; set; } = true;
}

public sealed class PasswordPolicyOptions
{
    public int MinLength { get; set; } = 8;
    public int MaxLength { get; set; } = 128;
    public bool RequireUppercase { get; set; } = true;
    public bool RequireLowercase { get; set; } = true;
    public bool RequireDigit { get; set; } = true;
    public bool RequireSpecialChar { get; set; } = true;
    public int PasswordHistoryCount { get; set; } = 3;
    public bool EnablePasswordHistory { get; set; } = false;
}

public sealed class UsernamePolicyOptions
{
    public int MinLength { get; set; } = 3;
    public int MaxLength { get; set; } = 50;
    public bool AllowSpace { get; set; } = false;
    public string AllowedSpecialChars { get; set; } = "._";
    public bool CaseInsensitive { get; set; } = true;
    public List<string> ReservedWords { get; set; } = new();
}

public sealed class SessionPolicyOptions
{
    public bool SingleSessionPerUser { get; set; } = true;
    public int SessionExpiryHours { get; set; } = 24;
    public int SessionCleanupIntervalMinutes { get; set; } = 60;
}

public sealed class PasswordResetOptions
{
    public int TokenExpiryMinutes { get; set; } = 15;
    public int TokenByteLength { get; set; } = 32;
    public string ClientBaseUrl { get; set; } = "";
    public string ResetPasswordPath { get; set; } = "/auth/reset-password";

    /// ถ้า true จะแนบ reset token ไปกับ HTTP response ด้วย ใช้ได้เฉพาะตอน dev/test บน localhost
    /// AuthService จะ throw ตอน startup ถ้าเปิดค่านี้พร้อม ASPNETCORE_ENVIRONMENT=Production
    public bool DevModeExposeToken { get; set; } = false;
}

public sealed class RateLimitingOptions
{
    public int LoginMaxRequests { get; set; } = 10;
    public int RegisterMaxRequests { get; set; } = 3;
    public int RefreshMaxRequests { get; set; } = 5;
    public int GlobalMaxRequests { get; set; } = 100;
    public int WindowSeconds { get; set; } = 60;
}

public sealed class TokenCleanupOptions
{
    public bool Enabled { get; set; } = true;
    public int RunEveryHours { get; set; } = 1;
    public int RevokedRefreshTokenRetentionDays { get; set; } = 30;
    public int InactiveSessionRetentionDays { get; set; } = 7;
    public int UsedOrRevokedResetTokenRetentionDays { get; set; } = 1;
}

public sealed class CollectionNamesOptions
{
    public string Users { get; set; } = "users";
    public string RefreshTokens { get; set; } = "refresh_tokens";
    public string UserSessions { get; set; } = "user_sessions";
    public string PasswordResetTokens { get; set; } = "password_reset_tokens";
    public string AuditLogs { get; set; } = "audit_logs";
    public string Permissions { get; set; } = "permissions";
    public string SystemConfigs { get; set; } = "system_configs";
}

public sealed class AuditOptions
{
    /// Resource name ที่ใช้ใน AuditLog.ResourceAsset
    public string ResourceName { get; set; } = "Auth";
}

public sealed class TrustedProxiesOptions
{
    public bool Enabled { get; set; } = false;
    public List<string> KnownProxyIps { get; set; } = new();
    public List<string> KnownProxyNetworks { get; set; } = new(); // CIDR เช่น "/"
}

public sealed class HttpsOptions
{
    public bool EnforceHttpsRedirect { get; set; } = true;
    public int HstsMaxAgeDays { get; set; } = 365;
}

/// <summary>
/// CORS ระบุ origin ของหน้าบ้านที่อนุญาตให้เรียก API ได้เท่านั้น
/// ปล่อยว่าง = บล็อค (fallback ไป https://localhost) แทนที่จะ AllowAnyOrigin
/// </summary>
public sealed class CorsOptions
{
    public List<string> AllowedOrigins { get; set; } = new();
}


// MessagesOptions user-facing messages ทั้งหมด
// สามารถ override ใน appsettings.json > Auth:Messages

public sealed class MessagesOptions
{
    // Login
    public string LoginInvalidCredentials { get; set; } = "Invalid username or password";
    public string LoginInvalidCredentialsShort { get; set; } = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
    public string LoginAccountLocked { get; set; } = "Account is temporarily locked. Please try again later.";
    public string LoginAutoLocked { get; set; } = "Account is locked due to too many failed login attempts. Please try again later.";
    public string LoginMissingFields { get; set; } = "กรุณากรอก username และ password";
    public string UserNotFoundOrInactive { get; set; } = "ไม่พบผู้ใช้หรือผู้ใช้ถูกปิดใช้งาน";
    public string AccountLocked { get; set; } = "บัญชีนี้ถูกล็อค";

    // Refresh Token
    public string RefreshInvalidToken { get; set; } = "Invalid or expired refresh token";
    public string RefreshTokenExpired { get; set; } = "Refresh token has expired";
    public string RefreshMissingToken { get; set; } = "กรุณากรอก Refresh Token";

    // Logout
    public string LogoutSuccessMsg { get; set; } = "ออกจากระบบสำเร็จ";

    // Reset Token
    public string ResetTokenInvalid { get; set; } = "Invalid or expired reset token";
    public string ResetTokenExpired { get; set; } = "Reset token has expired";
    public string ResetMissingFields { get; set; } = "กรุณากรอก Token และรหัสผ่านใหม่";

    // Register
    public string RegisterInvalidEmail { get; set; } = "รูปแบบอีเมลไม่ถูกต้อง";
    public string RegisterDuplicateUsername { get; set; } = "Username นี้มีอยู่ในระบบแล้ว (Duplicate)";
    public string RegisterDuplicateEmail { get; set; } = "Email นี้ถูกใช้แล้ว";

    // Lock / Unlock
    public string UserNotFound { get; set; } = "ไม่พบผู้ใช้ในระบบ";
    public string UserNotLocked { get; set; } = "ผู้ใช้ไม่ได้ถูก Lock";

    // Forgot Password
    public string ForgotPasswordReply { get; set; } = "หากมีบัญชีนี้อยู่ในระบบและมีอีเมลผูกไว้ ระบบได้ส่งลิงก์รีเซ็ตรหัสผ่านไปให้แล้ว";

    // Reset / Change Password
    public string PasswordResetSuccess { get; set; } = "Password reset successful. Please login with your new password.";
    public string PasswordChangedSuccess { get; set; } = "Password changed successfully. Please login again.";
    public string ChangePasswordCurrentIncorrect { get; set; } = "Current password is incorrect";
    public string ChangePasswordMissingFields { get; set; } = "กรุณากรอกรหัสผ่านเดิมและรหัสผ่านใหม่";
    public string PasswordHistoryDuplicate { get; set; } = "ห้ามใช้รหัสผ่านซ้ำกับ {0} รหัสล่าสุด";

    // Session
    public string SessionNotFound { get; set; } = "ไม่พบ session นี้";
    public string SessionRevoked { get; set; } = "ยกเลิก Session เรียบร้อย";

    // Username Validation
    public string UsernameRequired { get; set; } = "Username is required";
    public string UsernameMinLength { get; set; } = "Username ต้องมีความยาวอย่างน้อย {0} ตัวอักษร";
    public string UsernameMaxLength { get; set; } = "Username ต้องมีความยาวไม่เกิน {0} ตัวอักษร";
    public string UsernameInvalidFormat { get; set; } = "Username ใช้ได้เฉพาะตัวอักษร ตัวเลข และ {0} เท่านั้น";
    public string UsernameReserved { get; set; } = "Username นี้เป็นชื่อสงวน ไม่สามารถใช้ได้";
    public string UsernameNoSpace { get; set; } = "Username ต้องไม่มีช่องว่าง";
    public string UsernameNoEmoji { get; set; } = "Username ต้องไม่มีอีโมจิ";
    public string UsernameAllowedChars { get; set; } = "Username ใช้ได้เฉพาะตัวอักษร ตัวเลข . _ และ -";

    // Password Validation
    public string PasswordRequired { get; set; } = "Password is required";
    public string PasswordMinLength { get; set; } = "Password ต้องมีความยาวอย่างน้อย {0} ตัวอักษร";
    public string PasswordMaxLength { get; set; } = "Password ต้องมีความยาวไม่เกิน {0} ตัวอักษร";
    public string PasswordUppercase { get; set; } = "Password ต้องมีตัวพิมพ์ใหญ่อย่างน้อย 1 ตัว";
    public string PasswordLowercase { get; set; } = "Password ต้องมีตัวพิมพ์เล็กอย่างน้อย 1 ตัว";
    public string PasswordDigit { get; set; } = "Password ต้องมีตัวเลขอย่างน้อย 1 ตัว";
    public string PasswordSpecialChar { get; set; } = "Password ต้องมีอักขระพิเศษอย่างน้อย 1 ตัว";
    public string PasswordRequireUppercase { get; set; } = "รหัสผ่านต้องมีตัวพิมพ์ใหญ่อย่างน้อย 1 ตัว";
    public string PasswordRequireLowercase { get; set; } = "รหัสผ่านต้องมีตัวพิมพ์เล็กอย่างน้อย 1 ตัว";
    public string PasswordRequireDigit { get; set; } = "รหัสผ่านต้องมีตัวเลขอย่างน้อย 1 ตัว";
    public string PasswordRequireSpecialChar { get; set; } = "รหัสผ่านต้องมีอักขระพิเศษอย่างน้อย 1 ตัว";

    // Change Password
    public string ChangePassOldRequired { get; set; } = "กรุณากรอกรหัสผ่านเดิม";
    public string ChangePassNewRequired { get; set; } = "กรุณากรอกรหัสผ่านใหม่";
    public string ChangePassConfirmRequired { get; set; } = "กรุณากรอกยืนยันรหัสผ่าน";

    // Forgot/Reset Endpoint
    public string EmailRequired { get; set; } = "กรุณากรอกอีเมล";
    public string ResetTokenRequired { get; set; } = "กรุณากรอก Token";
    public string ResetNewPasswordRequired { get; set; } = "กรุณากรอกรหัสผ่านใหม่สำหรับรีเซ็ต";

    // Users
    public string UserCreateNoPermission { get; set; } = "คุณไม่มีสิทธิ์สร้างผู้ใช้";
    public string UserCreated { get; set; } = "สร้างผู้ใช้สำเร็จ";
    public string UserUpdated { get; set; } = "อัปเดตผู้ใช้สำเร็จ";
    public string UserDeleted { get; set; } = "ลบผู้ใช้สำเร็จ";
    public string UserDeletedSuccess { get; set; } = "ลบผู้ใช้สำเร็จ";
    public string UserNotFoundOnAction { get; set; } = "ไม่พบผู้ใช้";
    public string UserDuplicateUsername { get; set; } = "Username นี้มีอยู่แล้วในระบบ";
    public string UserDuplicateEmail { get; set; } = "Email นี้มีอยู่แล้วในระบบ";
    public string UserDeleteSelf { get; set; } = "ไม่สามารถลบบัญชีตนเองได้";
    public string UserCannotDeleteSelf { get; set; } = "คุณไม่สามารถลบผู้ใช้ด้วยตนเองได้";
    public string UserIdNotFoundInToken { get; set; } = "ไม่พบ User ID ใน Token";
    public string UserNotFoundEng { get; set; } = "User not found";
    public string UsernameDuplicate { get; set; } = "Username นี้มีอยู่ในระบบแล้ว";
    public string EmailDuplicate { get; set; } = "Email นี้มีอยู่ในระบบแล้ว";
    public string UserPermProfileNotFound { get; set; } = "ไม่พบ Permission Profile สำหรับผู้ใช้";
    public string UserPermProfileNotFoundSimple { get; set; } = "ไม่พบ Permission Profile";

    // Permission
    public string PermissionNotFound { get; set; } = "ไม่พบ Permission Profile";
    public string PermNotFound { get; set; } = "ไม่พบ Permission Profile";
    public string PermProfileNotFound { get; set; } = "ไม่พบ Permission Profile '{0}' ในระบบ";
    public string PermissionDeleted { get; set; } = "ลบ Permission Profile สำเร็จ";
    public string PermDeleted { get; set; } = "ลบ Permission Profile '{0}' สำเร็จ";
    public string CannotDeleteInUse { get; set; } = "ไม่สามารถลบ Profile นี้ได้เนื่องจากมีผู้ใช้ใช้งานอยู่";
    public string CannotDeleteSystem { get; set; } = "ไม่สามารถลบ System Permission Profile ได้";
    public string PermissionUpdated { get; set; } = "อัปเดต Permission Profile สำเร็จ";
    public string PermAlreadyExists { get; set; } = "Permission Profile '{0}' มีอยู่แล้วในระบบ";
    public string PermCannotDeleteSystem { get; set; } = "ไม่สามารถลบ System Permission Profile '{0}' ได้";
    public string PermCannotDeleteInUse { get; set; } = "ไม่สามารถลบ Profile '{0}' ได้เนื่องจากมีผู้ใช้ '{1}' ใช้งานอยู่";

    // Roles / Authorization
    public string RoleNotFoundInToken { get; set; } = "ไม่พบบทบาท (Role) ใน Token";

    // Audit
    public string AuditLoginSuccess { get; set; } = "Login สำเร็จ";
    public string AuditLoginFailed { get; set; } = "Login ล้มเหลว";
    public string AuditDescAccountLocked { get; set; } = "เข้าสู่ระบบล้มเหลว — บัญชีถูก Lock (LockedBy Admin)";
    public string AuditDescAutoLocked { get; set; } = "เข้าสู่ระบบล้มเหลว — บัญชีถูก Lock อัตโนมัติ (เกิน {0} ครั้งที่กำหนด)";
    public string AuditDescWrongPassword { get; set; } = "รหัสผ่านไม่ถูกต้อง (ครั้งที่ {0}/{1})";
    public string AuditDescLoginRole { get; set; } = "Login ด้วยสิทธิ์: {0}";
    public string AuditSeveritySuccess { get; set; } = "SUCCESS";
    public string AuditSeverityFailure { get; set; } = "FAILURE";
    public string AuditSeverityWarning { get; set; } = "WARNING";
    public string AuditSeverityInfo { get; set; } = "INFO";
    public string AuditDescUserNotFound { get; set; } = "ไม่พบผู้ใช้ในระบบ";
    public string AuditLogout { get; set; } = "Logout";
    public string AuditDescUserLoggedOut { get; set; } = "ผู้ใช้ออกจากระบบ";
    public string AuditRegister { get; set; } = "Register";
    public string AuditDescCreatedUser { get; set; } = "สร้างผู้ใช้ใหม่: {0}";
    public string AuditUnlockUser { get; set; } = "Unlock User";
    public string AuditDescUnlockedBy { get; set; } = "ปลดล็อคผู้ใช้ {0} โดย {1}";
    public string AuditLockUser { get; set; } = "Lock User";
    public string AuditDescLockedBy { get; set; } = "ล็อคผู้ใช้ {0} โดย {1}";
    public string AuditForgotPassword { get; set; } = "Forgot Password";
    public string AuditDescResetTokenSent { get; set; } = "ส่งลิงก์รีเซ็ตรหัสผ่านไปยัง {0}";
    public string AuditForceResetPassword { get; set; } = "Force Reset Password";
    public string AuditDescForceResetBy { get; set; } = "บังคับรีเซ็ตรหัสผ่านผู้ใช้ {0} โดย {1}";
    public string AuditPasswordChanged { get; set; } = "Password Changed";
    public string AuditDescPasswordResetViaToken { get; set; } = "รีเซ็ตรหัสผ่านสำเร็จ (via token)";
    public string AuditDescUserChangedPassword { get; set; } = "ผู้ใช้เปลี่ยนรหัสผ่านด้วยตนเอง";
    public string AuditRevokeSession { get; set; } = "Revoke Session";
    public string AuditDescRevokeSessionId { get; set; } = "ยกเลิก Session {0} โดย {1}";
    public string AuditResultSuccess { get; set; } = "SUCCESS";
    public string AuditResultFailed { get; set; } = "FAILED";

    // Misc
    public string InvalidEmailFormat { get; set; } = "รูปแบบอีเมลไม่ถูกต้อง";
    public string NoPermissionRegister { get; set; } = "คุณไม่มีสิทธิ์ในการลงทะเบียน (ต้องมี Permission key: {0})";

    // Validator (AuthOptionsValidator)
    public string ValSecretKeyMissing { get; set; } = "JWT SecretKey is missing or too short (min {0} characters). Set via ENV 'JwtSettings__SecretKey' or user-secrets.";
    public string ValDevModeInProd { get; set; } = "DevModeExposeToken cannot be enabled in Production environment.";
    public string ValTokenExpiryInvalid { get; set; } = "JWT AccessTokenExpiryMinutes or RefreshTokenExpiryDays must be greater than 0.";

    // DataAnnotation Validation Messages (const สำหรับ ErrorMessageResourceType)
    public const string ValRequiredEmail = "กรุณากรอกอีเมล";
    public const string ValInvalidEmail = "รูปแบบอีเมลไม่ถูกต้อง";
    public const string ValOldPasswordRequired = "กรุณากรอกรหัสผ่านเดิม";
    public const string ValNewPasswordRequired = "กรุณากรอกรหัสผ่านใหม่";
    public const string ValRequiredNewPassword = "กรุณากรอกรหัสผ่านใหม่";
    public const string ValConfirmPasswordRequired = "กรุณากรอกยืนยันรหัสผ่าน";

    // Email
    public string EmailResetSubject { get; set; } = "รีเซ็ตรหัสผ่าน — ระบบ DCR (Data Classification Registration)";

    // Seed
    public string SeedUserNoEmail { get; set; } = "Seed user '{0}' ไม่มี email — จะไม่สร้าง user นี้";
    public string SeedUserInvalidEmail { get; set; } = "Seed user '{0}' มี email ไม่ถูกต้อง ('{1}') — จะไม่สร้าง user นี้";
}

/// Static validation-message class for DataAnnotation ErrorMessageResourceType
public static class ValidationMessages
{
    public static string ValRequiredEmail => "กรุณากรอกอีเมล";
    public static string ValInvalidEmail => "รูปแบบอีเมลไม่ถูกต้อง";
    public static string ValOldPasswordRequired => "กรุณากรอกรหัสผ่านเดิม";
    public static string ValNewPasswordRequired => "กรุณากรอกรหัสผ่านใหม่";
    public static string ValRequiredNewPassword => "กรุณากรอกรหัสผ่านใหม่";
    public static string ValConfirmPasswordRequired => "กรุณากรอกยืนยันรหัสผ่าน";}
