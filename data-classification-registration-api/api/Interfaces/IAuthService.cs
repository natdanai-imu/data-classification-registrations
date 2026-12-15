using api.Models;

using api.Dtos.Auth;
namespace api.Interfaces
{
    public interface IAuthService
    {
        /// ตรวจสอบ username/password และคืน JWT + Refresh Token
        Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request, string? ip = null, string? browser = null, string? device = null);

        /// รับ refresh token ตรวจสอบ คืน JWT ใหม่ (และอาจคืน refresh token ใหม่ด้วย)
        Task<ApiResponse<RefreshResponse>> RefreshTokenAsync(RefreshRequest request);

        /// Revoke refresh token (logout) + deactivate session
        Task<ApiResponse<object>> LogoutAsync(string refreshToken);

        /// สร้างผู้ใช้ใหม่
        Task<ApiResponse<UserProfile>> RegisterUserAsync(RegisterUserRequest request);

        // Login Security

        /// Admin unlock user
        Task<ApiResponse<UserResponse>> UnlockUserAsync(string userId, string adminUsername);

        /// Admin lock user
        Task<ApiResponse<UserResponse>> LockUserAsync(string userId, string adminUsername);

        // Force Reset Password

        /// User ขอรีเซ็ตรหัสผ่าน (forgot password) คืน ResetTokenResponse
        Task<ApiResponse<ResetTokenResponse>> ForgotPasswordAsync(ForgotPasswordRequest request);

        /// Admin สร้าง reset token (Force Reset) คืน token สำหรับส่งให้ผู้ใช้
        Task<ApiResponse<ResetTokenResponse>> ForceResetPasswordAsync(ForceResetPasswordRequest request, string adminUsername);

        /// User รีเซ็ตรหัสผ่านโดยตรงตาม username (ไม่ส่งอีเมล/ไม่ใช้ token) — สำหรับหน้า forgot-password ฝั่งเว็บ
        Task<ApiResponse<object>> ResetPasswordByUsernameAsync(ResetByUsernameRequest request);

        /// User รีเซ็ตรหัสผ่านด้วย token
        Task<ApiResponse<object>> ResetPasswordWithTokenAsync(ResetPasswordRequest request);

        /// User เปลี่ยนรหัสผ่านเอง (ต้องรู้รหัสเดิม)
        Task<ApiResponse<object>> ChangePasswordAsync(string userId, string oldPassword, string newPassword);

        // Session Management

        /// ดึง active sessions ของ user
        Task<ApiResponse<List<SessionDto>>> GetActiveSessionsAsync(string userId);

        /// ยกเลิก session เดียว (user ต้องเป็นเจ้าของ session นั้น)
        Task<ApiResponse<object>> RevokeSessionAsync(string userId, string sessionId);
    }

    /// Wrapper response ตาม pattern ที่ frontend คาดหวัง: { success, data, message }
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }

        public static ApiResponse<T> Ok(T data) =>
            new() { Success = true, Data = data };

        public static ApiResponse<T> Fail(string message) =>
            new() { Success = false, Message = message };

        public static ApiResponse<T> Fail(string message, string errorCode) =>
            new() { Success = false, Message = message, ErrorCode = errorCode };
    }
}
