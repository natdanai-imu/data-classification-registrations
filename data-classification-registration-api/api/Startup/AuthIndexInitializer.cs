using api.Config;
using api.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace api.Startup;

/// <summary>
/// IHostedService ที่รันครั้งเดียวตอน startup สร้าง MongoDB indexes สำหรับ auth collections
/// Collection names อ่านจาก Auth:CollectionNames config
/// </summary>
public sealed class AuthIndexInitializer : IHostedService
{
    private readonly IMongoDatabase _db;
    private readonly IOptions<AuthOptions> _authOptions;
    private readonly ILogger<AuthIndexInitializer> _logger;

    public AuthIndexInitializer(IMongoDatabase db, IOptions<AuthOptions> authOptions, ILogger<AuthIndexInitializer> logger)
    {
        _db = db;
        _authOptions = authOptions;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            var coll = _authOptions.Value.CollectionNames;

            var refreshTokens = _db.GetCollection<RefreshToken>(coll.RefreshTokens);
            var sessions = _db.GetCollection<UserSession>(coll.UserSessions);
            var resetTokens = _db.GetCollection<PasswordResetToken>(coll.PasswordResetTokens);
            var users = _db.GetCollection<User>(coll.Users);

            // refresh_tokens indexes
            await refreshTokens.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<RefreshToken>(
                    Builders<RefreshToken>.IndexKeys.Ascending(t => t.Token),
                    new CreateIndexOptions { Unique = true, Name = "ux_refresh_token" }),
                // TTL index MongoDB ลบ document อัตโนมัติเมื่อ ExpiresAt ผ่านไปแล้ว
                new CreateIndexModel<RefreshToken>(
                    Builders<RefreshToken>.IndexKeys.Ascending(t => t.ExpiresAt),
                    new CreateIndexOptions { ExpireAfter = TimeSpan.Zero, Name = "ttl_refresh_token_expiry" }),
            }, ct);

            // user_sessions indexes
            await sessions.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<UserSession>(
                    Builders<UserSession>.IndexKeys.Ascending(s => s.UserId),
                    new CreateIndexOptions { Name = "ix_session_userid" }),
                new CreateIndexModel<UserSession>(
                    Builders<UserSession>.IndexKeys.Ascending(s => s.RefreshToken),
                    new CreateIndexOptions { Name = "ix_session_refreshtoken" }),
            }, ct);

            // password_reset_tokens indexes
            await resetTokens.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<PasswordResetToken>(
                    Builders<PasswordResetToken>.IndexKeys.Ascending(t => t.Token),
                    new CreateIndexOptions { Unique = true, Name = "ux_reset_token" }),
                new CreateIndexModel<PasswordResetToken>(
                    Builders<PasswordResetToken>.IndexKeys.Ascending(t => t.ExpiresAt),
                    new CreateIndexOptions { ExpireAfter = TimeSpan.Zero, Name = "ttl_reset_token_expiry" }),
            }, ct);

            // users indexes
            await users.Indexes.CreateOneAsync(
                new CreateIndexModel<User>(
                    Builders<User>.IndexKeys.Ascending(u => u.Username),
                    new CreateIndexOptions { Unique = true, Name = "ux_username" }),
                cancellationToken: ct);

            _logger.LogInformation("Auth MongoDB indexes ensured at startup.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Auth index creation encountered issues (may already exist): {Message}", ex.Message);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
