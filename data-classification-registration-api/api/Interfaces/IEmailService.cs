using api.Dtos.Auth;

namespace api.Interfaces;

/// Service for sending transactional emails (password reset, notifications)
public interface IEmailService
{
    /// Send a password reset email with a reset link/token
    Task<bool> SendPasswordResetEmailAsync(string toEmail, string username, string emailContent, int expiryMinutes);
}
