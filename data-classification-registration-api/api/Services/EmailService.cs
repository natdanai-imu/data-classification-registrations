using api.Config;
using api.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace api.Services;

/// MailKit-based email sender for transactional emails (password reset, notifications)
/// Email template อ่านจาก Templates/PasswordResetEmail.html
public class EmailService : IEmailService
{
    private readonly SmtpConfig _smtp;
    private readonly ILogger<EmailService> _logger;
    private readonly IFileProvider _fileProvider;
    private readonly AuthOptions _cfg;

    public EmailService(IOptions<SmtpConfig> smtpOptions, ILogger<EmailService> logger, IHostEnvironment env, IOptions<AuthOptions> authOptions)
    {
        _smtp = smtpOptions.Value;
        _cfg = authOptions.Value;
        _logger = logger;
        _fileProvider = env.ContentRootFileProvider;
    }

    public async Task<bool> SendPasswordResetEmailAsync(string toEmail, string username, string emailContent, int expiryMinutes)
    {
        if (string.IsNullOrWhiteSpace(_smtp.Host))
        {
            _logger.LogWarning("SMTP not configured — password reset email to {Email} skipped", toEmail);
            return false;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_smtp.FromName, _smtp.FromAddress));
            message.To.Add(new MailboxAddress(username, toEmail));
            message.Subject = _cfg?.Messages?.EmailResetSubject ?? "รีเซ็ตรหัสผ่าน — DCR";

            // อ่าน template จากไฟล์ (fallback เป็น inline ถ้าไม่อ่าน)
            var body = await LoadEmailTemplateAsync(username, emailContent, expiryMinutes);

            message.Body = new TextPart("html") { Text = body };

            using var client = new SmtpClient();

            if (_smtp.UseSsl)
                await client.ConnectAsync(_smtp.Host, _smtp.Port, MailKit.Security.SecureSocketOptions.SslOnConnect);
            else
                await client.ConnectAsync(_smtp.Host, _smtp.Port, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable);

            if (!string.IsNullOrWhiteSpace(_smtp.Username))
                await client.AuthenticateAsync(_smtp.Username, _smtp.Password);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("Password reset email sent to {Email}", toEmail);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email}", toEmail);
            return false;
        }
    }

    private async Task<string> LoadEmailTemplateAsync(string username, string emailContent, int expiryMinutes)
    {
        var templateFile = _fileProvider.GetFileInfo("Templates/PasswordResetEmail.html");
        if (templateFile.Exists)
        {
            var template = await System.IO.File.ReadAllTextAsync(templateFile.PhysicalPath!);
            return template
                .Replace("{username}", username)
                .Replace("{emailContent}", emailContent)
                .Replace("{expiryMinutes}", expiryMinutes.ToString());
        }

        // Fallback: inline template ถ้าไม่มีไฟล์
        _logger.LogWarning("Email template not found at Templates/PasswordResetEmail.html — using inline fallback");
        var isLink = emailContent.Contains("://");
        return $"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"></head>
            <body style="font-family: 'Sarabun', Tahoma, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;">
                <h2 style="color: #2563eb;">รีเซ็ตรหัสผ่าน — DCR</h2>
                <p>สวัสดีคุณ <strong>{username}</strong>,</p>
                <p>เราได้รับคำขอรีเซ็ตรหัสผ่านสำหรับบัญชีของคุณที่ระบบ
                <strong>Data Classification Registration (DCR)</strong></p>
                <div style="background: #f3f4f6; border-radius: 8px; padding: 16px; margin: 16px 0; text-align: center;">
                    <p style="margin: 0 0 8px; color: #6b7280; font-size: 14px;">คลิกปุ่มด้านล่างเพื่อรีเซ็ตรหัสผ่าน</p>
                    <a href="{emailContent}" style="display: inline-block; padding: 12px 24px; background: #2563eb; color: #ffffff; text-decoration: none; border-radius: 6px; font-weight: bold; font-size: 16px;">รีเซ็ตรหัสผ่าน</a>
                    <p style="margin: 8px 0 0; color: #ef4444; font-size: 13px;">ลิงก์นี้จะหมดอายุใน {expiryMinutes} นาที</p>
                </div>
                <p>หากคุณไม่ได้ขอรีเซ็ตรหัสผ่าน กรุณาติดต่อผู้ดูแลระบบทันที</p>
                <hr style="border: none; border-top: 1px solid #e5e7eb; margin: 24px 0;">
                <p style="color: #9ca3af; font-size: 12px; text-align: center;">
                    อีเมลนี้ถูกส่งโดยอัตโนมัติจากระบบ DCR — กรุณาอย่าตอบกลับ
                </p>
            </body>
            </html>
            """;
    }
}
