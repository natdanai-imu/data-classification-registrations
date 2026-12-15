using System.Text.RegularExpressions;
using api.Config;
using api.Models;
using api.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace api.Startup;

/// IHostedService สำหรับ seed users และ permission profiles ตอน startup ()
/// Profiles อ่านจาก AuthSeed:Profiles ใน appsettings.json (ไม่ hardcode)
/// Users อ่านจาก AuthSeed:Users ใน appsettings.json หรือ secrets
/// HashSecure (PBKDF-HMAC-SHA) ตั้งแต่ seed
public sealed class AuthSeedInitializer : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly IOptions<AuthOptions> _authOptions;
    private readonly ILogger<AuthSeedInitializer> _logger;

    public AuthSeedInitializer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        IOptions<AuthOptions> authOptions,
        ILogger<AuthSeedInitializer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _authOptions = authOptions;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            var coll = _authOptions.Value.CollectionNames;
            var usersCol = db.GetCollection<User>(coll.Users);
            var permCol = db.GetCollection<Permission>(coll.Permissions);

            // Seed Permission Profiles from config
            var defaultProfiles = _configuration
                .GetSection("AuthSeed:Profiles")
                .Get<List<AuthSeedProfileConfig>>();

            if (defaultProfiles != null)
            {
                foreach (var p in defaultProfiles)
                {
                    var exists = await permCol.Find(d => d.Name == p.Name).AnyAsync(cancellationToken: ct);
                    if (!exists)
                    {
                        await permCol.InsertOneAsync(new Permission
                        {
                            Name = p.Name,
                            Description = p.Description,
                            IsSystemPermission = p.IsSystem,
                            Keys = p.Keys,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        }, cancellationToken: ct);
                        _logger.LogInformation("Created permission profile: {Name}", p.Name);
                    }
                }
            }

            // Migrate existing users: set PasswordChangedAt if missing
            var pwMigrationResult = await usersCol.UpdateManyAsync(
                u => u.PasswordChangedAt == null,
                Builders<User>.Update.Set(u => u.PasswordChangedAt, DateTime.UtcNow),
                cancellationToken: ct);
            if (pwMigrationResult.ModifiedCount > 0)
                _logger.LogInformation("Set PasswordChangedAt for {Count} users", pwMigrationResult.ModifiedCount);

            // Seed Users from config
            var seedUsers = _configuration.GetSection("AuthSeed:Users")
                .Get<List<AuthSeedUserConfig>>();
            if (seedUsers != null)
            {
                foreach (var su in seedUsers)
                {
                    var exists = await usersCol.Find(u => u.Username == su.Username).AnyAsync(cancellationToken: ct);
                    if (exists)
                    {
                        _logger.LogInformation("Skip existing user: {User}", su.Username);
                        continue;
                    }

                    // Validate email
                    if (string.IsNullOrWhiteSpace(su.Email))
                    {
                        _logger.LogWarning(
                            "Seed user '{Username}' ไม่มี email — จะไม่สามารถใช้ forgot-password ได้",
                            su.Username);
                    }
                    else if (!IsValidEmailFormat(su.Email))
                    {
                        throw new InvalidOperationException(
                            $"Seed user '{su.Username}' มี email รูปแบบไม่ถูกต้อง: {su.Email}");
                    }

                    // HashSecure (PBKDF) ไม่ใช้ legacy hash
                    var hasher = new PasswordHasher();
                    var (hash, salt) = hasher.HashSecure(su.Password);

                    await usersCol.InsertOneAsync(new User
                    {
                        Username = su.Username,
                        PasswordHash = hash,
                        PasswordSalt = salt,
                        FullName = su.FullName,
                        Email = su.Email ?? "",
                        PermissionId = su.Role,
                        DepartmentCode = su.DepartmentCode,
                        IsActive = true,
                        PasswordChangedAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow,
                    }, cancellationToken: ct);
                    _logger.LogInformation("Created seed user: {User} (role: {Role})", su.Username, su.Role);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auth seed initialization failed: {Message}", ex.Message);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private static bool IsValidEmailFormat(string email)
    {
        if (email.Length > 254) return false;
        if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$"))
            return false;
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private sealed class AuthSeedProfileConfig
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public bool IsSystem { get; set; } = true;
        public Dictionary<string, bool> Keys { get; set; } = new();
    }

    private sealed class AuthSeedUserConfig
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public string DepartmentCode { get; set; } = "";
        public string? Email { get; set; }
    }
}
