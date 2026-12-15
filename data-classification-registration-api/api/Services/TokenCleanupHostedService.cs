using api.Config;
using api.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace api.Services;

/// Background service สำหรับ cleanup token/session ที่ถูก revoke/expired ก่อน TTL ()
/// TTL index () จัดการ token ที่หมดอายุตามธรรมชาติ
/// job นี้จัดการส่วนที่ TTL ไม่ครอบคลุม:
/// - Refresh token ที่ถูก revoke ก่อนเวลา (ยังไม่ถึง ExpiresAt)
/// - Session ที่ inactive มานาน
/// - Reset token ที่ใช้/revoke แล้วแต่ค้างอยู่
public sealed class TokenCleanupHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<AuthOptions> _options;
    private readonly ILogger<TokenCleanupHostedService> _logger;

    public TokenCleanupHostedService(
        IServiceScopeFactory scopeFactory,
        IOptions<AuthOptions> options,
        ILogger<TokenCleanupHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var cfg = _options.Value.TokenCleanup;
        if (!cfg.Enabled)
        {
            _logger.LogInformation("TokenCleanup is disabled via config.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();

                var refreshTokens = db.GetCollection<RefreshToken>("refresh_tokens");
                var sessions = db.GetCollection<UserSession>("user_sessions");
                var resetTokens = db.GetCollection<PasswordResetToken>("password_reset_tokens");

                var refreshResult = await refreshTokens.DeleteManyAsync(
                    t => t.IsRevoked && t.ExpiresAt < DateTime.UtcNow.AddDays(-cfg.RevokedRefreshTokenRetentionDays),
                    stoppingToken);

                var sessionResult = await sessions.DeleteManyAsync(
                    s => !s.IsActive && s.ExpireTime < DateTime.UtcNow.AddDays(-cfg.InactiveSessionRetentionDays),
                    stoppingToken);

                var resetResult = await resetTokens.DeleteManyAsync(
                    t => (t.IsUsed || t.IsRevoked) &&
                         t.ExpiresAt < DateTime.UtcNow.AddDays(-cfg.UsedOrRevokedResetTokenRetentionDays),
                    stoppingToken);

                if (refreshResult.DeletedCount > 0 || sessionResult.DeletedCount > 0 || resetResult.DeletedCount > 0)
                {
                    _logger.LogInformation(
                        "TokenCleanup: removed {RefreshTokens} refresh tokens, {Sessions} sessions, {ResetTokens} reset tokens",
                        refreshResult.DeletedCount, sessionResult.DeletedCount, resetResult.DeletedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // แอปพลิเคชันกำลังปิดตัวลง (Graceful Shutdown)
                break;
            }
            catch (Exception ex)
            {
                // อย่าให้ background job ตายทั้ง process log แล้ว retry รอบถัดไป
                _logger.LogError(ex, "TokenCleanup run failed");
            }

            try
            {
                await Task.Delay(TimeSpan.FromHours(cfg.RunEveryHours), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // แอปพลิเคชันกำลังปิดตัวลง ให้จบการทำงานโดยไม่ throw exception
                break;
            }
        }
    }
}
