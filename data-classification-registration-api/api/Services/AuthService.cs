using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using api.Interfaces;
using api.Models;
using api.Config;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using api.Dtos.Auth;

namespace api.Services;

public class AuthService : IAuthService
{
    private readonly IMongoCollection<User> _usersCollection;
    private readonly IMongoCollection<RefreshToken> _refreshTokensCollection;
    private readonly IMongoCollection<UserSession> _sessionsCollection;
    private readonly IMongoCollection<PasswordResetToken> _resetTokensCollection;
    private readonly IMongoCollection<AuditLog> _auditLogCollection;
    private readonly IOptions<AuthOptions> _authOptions;
    private readonly IPasswordHasher _hasher;
    private readonly IEmailService _emailService;
    private readonly IPermissionService _permissionService;

    public AuthService(
        IMongoDatabase database,
        IOptions<AuthOptions> authOptions,
        IPasswordHasher hasher,
        IEmailService emailService,
        IPermissionService permissionService)
    {
        var coll = authOptions.Value.CollectionNames;
        _usersCollection = database.GetCollection<User>(coll.Users);
        _refreshTokensCollection = database.GetCollection<RefreshToken>(coll.RefreshTokens);
        _sessionsCollection = database.GetCollection<UserSession>(coll.UserSessions);
        _resetTokensCollection = database.GetCollection<PasswordResetToken>(coll.PasswordResetTokens);
        _auditLogCollection = database.GetCollection<AuditLog>(coll.AuditLogs);
        _authOptions = authOptions;
        _hasher = hasher;
        _emailService = emailService;
        _permissionService = permissionService;
    }

    private AuthOptions Cfg => _authOptions.Value;

    // LOGIN
    public async Task<ApiResponse<LoginResponse>> LoginAsync(
        LoginRequest request, string? ip = null, string? browser = null, string? device = null)
    {
        var user = await _usersCollection
            .Find(u => u.Username == request.Username && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            await WriteAuditLog(request.Username, ip ?? "", browser ?? "", device ?? "",
                Cfg.Messages.AuditLoginFailed, Cfg.Messages.AuditDescUserNotFound, Cfg.Messages.AuditSeverityFailure);
            return ApiResponse<LoginResponse>.Fail(Cfg.Messages.LoginInvalidCredentials);
        }

        // Check lock
        if (user.IsLocked)
        {
            if (Cfg.LoginSecurity.AutoUnlockEnabled && user.LockedAt.HasValue)
            {
                var elapsed = DateTime.UtcNow - user.LockedAt.Value;
                if (elapsed.TotalMinutes >= Cfg.LoginSecurity.LockDurationMinutes)
                {
                    user.IsLocked = false;
                    user.LoginFailedCount = 0;
                    user.LockedAt = null;
                    user.LockedBy = null;
                }
            }

            if (user.IsLocked)
            {
                await WriteAuditLog(user.Username, ip ?? "", browser ?? "", device ?? "",
                    Cfg.Messages.AuditLoginFailed, Cfg.Messages.AuditDescAccountLocked, Cfg.Messages.AuditSeverityFailure);
                return ApiResponse<LoginResponse>.Fail(
                    Cfg.Messages.LoginAccountLocked, "LOCKED");
            }
        }

        // Verify password (รองรับทั้ง secure PBKDF และ legacy HMACSHA)
        bool isPasswordCorrect;
        bool needsHashUpgrade = false;

        if (!string.IsNullOrEmpty(user.PasswordSalt))
        {
            isPasswordCorrect = _hasher.VerifySecure(request.Password, user.PasswordHash, user.PasswordSalt);
        }
        else
        {
            isPasswordCorrect = _hasher.VerifyLegacy(request.Password, user.PasswordHash, user.Username);
            if (isPasswordCorrect)
            {
                needsHashUpgrade = true;
            }
        }

        if (!isPasswordCorrect)
        {
            user.LoginFailedCount++;
            user.LastFailedLogin = DateTime.UtcNow;

            if (user.LoginFailedCount >= Cfg.LoginSecurity.MaxLoginAttempts)
            {
                user.IsLocked = true;
                user.LockedAt = DateTime.UtcNow;
                user.LockedBy = null;

                await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);
                await WriteAuditLog(user.Username, ip ?? "", browser ?? "", device ?? "",
                    Cfg.Messages.AuditLoginFailed, string.Format(Cfg.Messages.AuditDescAutoLocked, user.LoginFailedCount), Cfg.Messages.AuditSeverityWarning);
                return ApiResponse<LoginResponse>.Fail(
                    Cfg.Messages.LoginAutoLocked, "LOCKED");
            }

            await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);
            await WriteAuditLog(user.Username, ip ?? "", browser ?? "", device ?? "",
                Cfg.Messages.AuditLoginFailed, string.Format(Cfg.Messages.AuditDescWrongPassword, user.LoginFailedCount, Cfg.LoginSecurity.MaxLoginAttempts), Cfg.Messages.AuditSeverityFailure);
            return ApiResponse<LoginResponse>.Fail(Cfg.Messages.LoginInvalidCredentials);
        }

        // Successful login
        user.LoginFailedCount = 0;
        user.IsLocked = false;
        user.LockedAt = null;
        user.LockedBy = null;
        user.LastLoginAt = DateTime.UtcNow;

        // Upgrade hash if it was using legacy method
        if (needsHashUpgrade)
        {
            var (newHash, newSalt) = _hasher.HashSecure(request.Password);
            user.PasswordHash = newHash;
            user.PasswordSalt = newSalt;
            user.PasswordChangedAt = DateTime.UtcNow;
        }

        user.UpdatedAt = DateTime.UtcNow;

        // Single session policy
        if (Cfg.SessionPolicy.SingleSessionPerUser)
        {
            await _sessionsCollection.UpdateManyAsync(
                s => s.UserId == user.Id && s.IsActive,
                Builders<UserSession>.Update.Set(s => s.IsActive, false));

            // ต้อง revoke เก่าก่อน create ใหม่เท่านั้น
            // (ถ้า revoke ทีหลัง จะกระทบ token ที่เพิ่งสร้าง)
        }

        // สร้าง sessionId ล่วงหน้า เพื่อผูกเป็น JTI claim ใน JWT (เตะ token เก่าทันที)
        var sessionId = Guid.NewGuid().ToString("N");

        var (accessToken, expiresIn) = GenerateJwtToken(user, sessionId);
        var refreshToken = await GenerateAndStoreRefreshToken(user);

        var session = new UserSession
        {
            SessionId = sessionId,
            UserId = user.Id ?? string.Empty,
            Username = user.Username,
            RefreshToken = refreshToken,
            LoginTime = DateTime.UtcNow,
            LastActivity = DateTime.UtcNow,
            ExpireTime = DateTime.UtcNow.AddHours(Cfg.SessionPolicy.SessionExpiryHours),
            Browser = browser,
            Device = device,
            IP = ip,
            IsActive = true
        };
        await _sessionsCollection.InsertOneAsync(session);

        await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);
        await WriteAuditLog(user.Username, ip ?? "", browser ?? "", device ?? "",
            Cfg.Messages.AuditLoginSuccess, string.Format(Cfg.Messages.AuditDescLoginRole, user.PermissionId), Cfg.Messages.AuditSeveritySuccess);

        var profile = MapToProfile(user, accessToken);
        var response = new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = expiresIn,
            TokenType = Cfg.Jwt.TokenType,
            User = profile
        };

        return ApiResponse<LoginResponse>.Ok(response);
    }

    // REFRESH TOKEN
    public async Task<ApiResponse<RefreshResponse>> RefreshTokenAsync(RefreshRequest request)
    {
        var storedToken = await _refreshTokensCollection
            .Find(t => t.Token == request.RefreshToken && !t.IsRevoked)
            .FirstOrDefaultAsync();

        if (storedToken == null)
            return ApiResponse<RefreshResponse>.Fail(Cfg.Messages.RefreshInvalidToken);

        if (storedToken.ExpiresAt < DateTime.UtcNow)
        {
            await _refreshTokensCollection.UpdateOneAsync(
                t => t.Id == storedToken.Id,
                Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));
            return ApiResponse<RefreshResponse>.Fail(Cfg.Messages.RefreshTokenExpired);
        }

        // Revoke old refresh token (rotation)
        await _refreshTokensCollection.UpdateOneAsync(
            t => t.Id == storedToken.Id,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        var user = await _usersCollection
            .Find(u => u.Id == storedToken.UserId && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null)
            return ApiResponse<RefreshResponse>.Fail(Cfg.Messages.UserNotFoundOrInactive);

        if (user.IsLocked)
            return ApiResponse<RefreshResponse>.Fail(Cfg.Messages.AccountLocked);

        var (newAccessToken, expiresIn) = GenerateJwtToken(user);
        var newRefreshToken = await GenerateAndStoreRefreshToken(user);

        await _sessionsCollection.UpdateOneAsync(
            s => s.RefreshToken == request.RefreshToken && s.IsActive,
            Builders<UserSession>.Update
                .Set(s => s.RefreshToken, newRefreshToken)
                .Set(s => s.LastActivity, DateTime.UtcNow));

        var response = new RefreshResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = expiresIn,
            TokenType = Cfg.Jwt.TokenType
        };

        return ApiResponse<RefreshResponse>.Ok(response);
    }

    // LOGOUT
    public async Task<ApiResponse<object>> LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
            return ApiResponse<object>.Ok(new { });

        await _refreshTokensCollection.UpdateOneAsync(
            t => t.Token == refreshToken,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        var session = await _sessionsCollection.FindOneAndUpdateAsync(
            s => s.RefreshToken == refreshToken && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));

        if (session != null)
        {
            await WriteAuditLog(session.Username, session.IP ?? "", session.Browser ?? "", session.Device ?? "",
                Cfg.Messages.AuditLogout, Cfg.Messages.AuditDescUserLoggedOut, Cfg.Messages.AuditSeveritySuccess);
        }

        return ApiResponse<object>.Ok(new { });
    }

    // REGISTER
    public async Task<ApiResponse<UserProfile>> RegisterUserAsync(RegisterUserRequest request)
    {
        // . Username validation
        var usernameError = ValidateUsername(request.Username);
        if (usernameError != null)
            return ApiResponse<UserProfile>.Fail(usernameError);

        // . Password validation
        var passwordError = ValidatePassword(request.Password);
        if (passwordError != null)
            return ApiResponse<UserProfile>.Fail(passwordError);

        // . Email format validation
        if (!string.IsNullOrWhiteSpace(request.Email) && !IsValidEmailFormat(request.Email))
            return ApiResponse<UserProfile>.Fail(Cfg.Messages.RegisterInvalidEmail);

        // . Duplicate checks
        var existingUser = await _usersCollection
            .Find(u => u.Username == request.Username)
            .FirstOrDefaultAsync();
        if (existingUser != null)
            return ApiResponse<UserProfile>.Fail(Cfg.Messages.RegisterDuplicateUsername);

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var emailUser = await _usersCollection
                .Find(u => u.Email == request.Email)
                .FirstOrDefaultAsync();
            if (emailUser != null)
                return ApiResponse<UserProfile>.Fail(Cfg.Messages.RegisterDuplicateEmail);
        }

        // . Hash ด้วย PBKDF ทันที ไม่มี legacy hash
        var (hash, salt) = _hasher.HashSecure(request.Password);

        var user = new User
        {
            Username = request.Username,
            PasswordHash = hash,
            PasswordSalt = salt,
            FullName = request.FullName,
            Email = request.Email ?? "",
            PermissionId = request.PermissionId,
            DepartmentCode = request.DepartmentCode,
            IsActive = true,
            LoginFailedCount = 0,
            IsLocked = false,
            PasswordChangedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _usersCollection.InsertOneAsync(user);
        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditRegister, string.Format(Cfg.Messages.AuditDescCreatedUser, user.PermissionId), Cfg.Messages.AuditSeveritySuccess);

        var (accessToken, _) = GenerateJwtToken(user);
        var profile = MapToProfile(user, accessToken);

        return ApiResponse<UserProfile>.Ok(profile);
    }

    // UNLOCK / LOCK (Admin)
    public async Task<ApiResponse<UserResponse>> UnlockUserAsync(string userId, string adminUsername)
    {
        var user = await _usersCollection.Find(u => u.Id == userId).FirstOrDefaultAsync();
        if (user == null)
            return ApiResponse<UserResponse>.Fail(Cfg.Messages.UserNotFound);

        if (!user.IsLocked && user.LoginFailedCount == 0)
            return ApiResponse<UserResponse>.Fail(Cfg.Messages.UserNotLocked);

        user.IsLocked = false;
        user.LoginFailedCount = 0;
        user.LockedAt = null;
        user.LockedBy = null;
        user.UpdatedAt = DateTime.UtcNow;

        await _usersCollection.ReplaceOneAsync(u => u.Id == userId, user);
        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditUnlockUser, string.Format(Cfg.Messages.AuditDescUnlockedBy, user.Username, adminUsername), Cfg.Messages.AuditSeveritySuccess);

        return ApiResponse<UserResponse>.Ok(MapToUserResponse(user));
    }

    public async Task<ApiResponse<UserResponse>> LockUserAsync(string userId, string adminUsername)
    {
        var user = await _usersCollection.Find(u => u.Id == userId).FirstOrDefaultAsync();
        if (user == null)
            return ApiResponse<UserResponse>.Fail(Cfg.Messages.UserNotFound);

        user.IsLocked = true;
        user.LockedAt = DateTime.UtcNow;
        user.LockedBy = adminUsername;
        user.UpdatedAt = DateTime.UtcNow;

        await _usersCollection.ReplaceOneAsync(u => u.Id == userId, user);
        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditLockUser, string.Format(Cfg.Messages.AuditDescLockedBy, user.Username, adminUsername), Cfg.Messages.AuditSeverityWarning);

        await _sessionsCollection.UpdateManyAsync(
            s => s.UserId == userId && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));

        await _refreshTokensCollection.UpdateManyAsync(
            t => t.UserId == userId && !t.IsRevoked,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        return ApiResponse<UserResponse>.Ok(MapToUserResponse(user));
    }

    // FORGOT PASSWORD ไม่ leak token ใน response
    public async Task<ApiResponse<ResetTokenResponse>> ForgotPasswordAsync(ForgotPasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request?.Email))
            return ApiResponse<ResetTokenResponse>.Ok(new ResetTokenResponse
            {
                Message = Cfg.Messages.ForgotPasswordReply
            });

        var user = await _usersCollection
            .Find(u => u.Email == request.Email && u.IsActive)
            .FirstOrDefaultAsync();

        // Timing-safe: response เวลาเท่ากันไม่ว่า user มีอยู่จริงหรือไม่
        if (user == null || string.IsNullOrWhiteSpace(user.Email))
        {
            await Task.Delay(Random.Shared.Next(50, 150));
            return ApiResponse<ResetTokenResponse>.Ok(new ResetTokenResponse
            {
                Message = Cfg.Messages.ForgotPasswordReply
            });
        }

        // Revoke existing active reset tokens
        await _resetTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsUsed && !t.IsRevoked,
            Builders<PasswordResetToken>.Update
                .Set(t => t.IsRevoked, true)
                .Set(t => t.RevokedAt, DateTime.UtcNow));

        // Generate reset token
        var tokenBytes = RandomNumberGenerator.GetBytes(Cfg.PasswordReset.TokenByteLength);
        var tokenString = Convert.ToBase64String(tokenBytes);
        var hashedToken = HashSha256(tokenString);

        var expiresAt = DateTime.UtcNow.AddMinutes(Cfg.PasswordReset.TokenExpiryMinutes);
        var resetToken = new PasswordResetToken
        {
            Token = hashedToken,
            UserId = user.Id ?? string.Empty,
            Username = user.Username,
            Email = user.Email,
            ExpiresAt = expiresAt,
            CreatedAt = DateTime.UtcNow,
            IsUsed = false,
            IsRevoked = false
        };

        await _resetTokensCollection.InsertOneAsync(resetToken);

        // Generate reset link or use raw token (fallback)
        var clientUrl = Cfg.PasswordReset.ClientBaseUrl;
        string emailPayload;
        if (!string.IsNullOrWhiteSpace(clientUrl))
        {
            var resetPath = Cfg.PasswordReset.ResetPasswordPath.TrimStart('/');
            var encodedToken = Uri.EscapeDataString(tokenString);
            emailPayload = $"{clientUrl.TrimEnd('/')}/{resetPath}?token={encodedToken}";
        }
        else
        {
            emailPayload = tokenString; // fallback: ส่ง token string
        }
        await _emailService.SendPasswordResetEmailAsync(
            user.Email, user.Username, emailPayload, Cfg.PasswordReset.TokenExpiryMinutes);
        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditForgotPassword, string.Format(Cfg.Messages.AuditDescResetTokenSent, user.Email), Cfg.Messages.AuditSeverityInfo);

        var response = new ResetTokenResponse
        {
            ExpiresInMinutes = Cfg.PasswordReset.TokenExpiryMinutes,
            Message = Cfg.Messages.ForgotPasswordReply
        };

        // DevModeExposeToken validator ใน บล็อกใน Production
        if (Cfg.PasswordReset.DevModeExposeToken)
            response.DebugResetToken = tokenString;

        return ApiResponse<ResetTokenResponse>.Ok(response);
    }

    // FORCE RESET PASSWORD (Admin) NewPassword required
    public async Task<ApiResponse<ResetTokenResponse>> ForceResetPasswordAsync(
        ForceResetPasswordRequest request, string adminUsername)
    {
        var user = await _usersCollection
            .Find(u => u.Id == request.UserId && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null)
            return ApiResponse<ResetTokenResponse>.Fail(Cfg.Messages.UserNotFound);

        // Validate new password
        var passwordError = ValidatePassword(request.NewPassword);
        if (passwordError != null)
            return ApiResponse<ResetTokenResponse>.Fail(passwordError);

        // Check password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            foreach (var oldHash in user.PasswordHistory)
            {
                if (_hasher.VerifySecure(request.NewPassword, oldHash, user.PasswordSalt))
                    return ApiResponse<ResetTokenResponse>.Fail(
                        string.Format(Cfg.Messages.PasswordHistoryDuplicate, Cfg.PasswordPolicy.PasswordHistoryCount));
            }
        }

        // Revoke existing reset tokens
        await _resetTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsUsed && !t.IsRevoked,
            Builders<PasswordResetToken>.Update
                .Set(t => t.IsRevoked, true)
                .Set(t => t.RevokedAt, DateTime.UtcNow));

        // Generate reset token
        var tokenBytes = RandomNumberGenerator.GetBytes(Cfg.PasswordReset.TokenByteLength);
        var tokenString = Convert.ToBase64String(tokenBytes)
            .Replace("/", "_")
            .Replace("+", "-")
            .TrimEnd('=');

        var resetToken = new PasswordResetToken
        {
            Token = tokenString,
            UserId = user.Id ?? string.Empty,
            Username = user.Username,
            Email = user.Email,
            ExpiresAt = DateTime.UtcNow.AddMinutes(Cfg.PasswordReset.TokenExpiryMinutes),
            CreatedAt = DateTime.UtcNow,
            IsUsed = false,
            IsRevoked = false
        };
        await _resetTokensCollection.InsertOneAsync(resetToken);

        // Directly set new password PBKDF-SHA ()
        var (forceHash, forceSalt) = _hasher.HashSecure(request.NewPassword);
        user.PasswordHash = forceHash;
        user.PasswordSalt = forceSalt;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.LoginFailedCount = 0;
        user.IsLocked = false;
        user.LockedAt = null;
        user.LockedBy = null;
        user.UpdatedAt = DateTime.UtcNow;

        // Password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            user.PasswordHistory.Add(forceHash);
            var keep = Cfg.PasswordPolicy.PasswordHistoryCount;
            if (user.PasswordHistory.Count > keep)
                user.PasswordHistory = user.PasswordHistory
                    .Skip(user.PasswordHistory.Count - keep).ToList();
        }

        await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);

        // Revoke all sessions & refresh tokens
        await _sessionsCollection.UpdateManyAsync(
            s => s.UserId == user.Id && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));
        await _refreshTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsRevoked,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditForceResetPassword, string.Format(Cfg.Messages.AuditDescForceResetBy, user.Username, adminUsername), Cfg.Messages.AuditSeverityWarning);

        return ApiResponse<ResetTokenResponse>.Ok(new ResetTokenResponse
        {
            Token = tokenString,
            ExpiresAt = resetToken.ExpiresAt,
            ExpiresInMinutes = Cfg.PasswordReset.TokenExpiryMinutes
        });
    }

    // RESET PASSWORD BY USERNAME (Direct, no email/token) — for web forgot-password flow
    // หา user ตาม Username -> ตรวจ password policy -> hash -> รีเซ็ตตรง (ไม่ส่งอีเมล ไม่สร้าง token)
    public async Task<ApiResponse<object>> ResetPasswordByUsernameAsync(ResetByUsernameRequest request)
    {
        var user = await _usersCollection
            .Find(u => u.Username == request.Username && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null)
            return ApiResponse<object>.Fail(Cfg.Messages.UserNotFoundOrInactive);

        // Validate new password
        var passwordError = ValidatePassword(request.NewPassword);
        if (passwordError != null)
            return ApiResponse<object>.Fail(passwordError);

        // Check password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            foreach (var oldHash in user.PasswordHistory)
            {
                if (_hasher.VerifySecure(request.NewPassword, oldHash, user.PasswordSalt))
                    return ApiResponse<object>.Fail(
                        string.Format(Cfg.Messages.PasswordHistoryDuplicate, Cfg.PasswordPolicy.PasswordHistoryCount));
            }
        }

        // Directly set new password PBKDF-SHA
        var (forceHash, forceSalt) = _hasher.HashSecure(request.NewPassword);
        user.PasswordHash = forceHash;
        user.PasswordSalt = forceSalt;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.LoginFailedCount = 0;
        user.IsLocked = false;
        user.LockedAt = null;
        user.LockedBy = null;
        user.UpdatedAt = DateTime.UtcNow;

        // Password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            user.PasswordHistory.Add(forceHash);
            var keep = Cfg.PasswordPolicy.PasswordHistoryCount;
            if (user.PasswordHistory.Count > keep)
                user.PasswordHistory = user.PasswordHistory
                    .Skip(user.PasswordHistory.Count - keep).ToList();
        }

        await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);

        // Revoke all sessions & refresh tokens (บังคับให้ล็อกอินใหม่)
        await _sessionsCollection.UpdateManyAsync(
            s => s.UserId == user.Id && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));
        await _refreshTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsRevoked,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditForceResetPassword,
            string.Format(Cfg.Messages.AuditDescForceResetBy, user.Username, request.Username),
            Cfg.Messages.AuditSeverityWarning);

        return ApiResponse<object>.Ok(Cfg.Messages.PasswordResetSuccess);
    }

    // RESET PASSWORD WITH TOKEN (User)
    public async Task<ApiResponse<object>> ResetPasswordWithTokenAsync(ResetPasswordRequest request)
    {
        var hashedRequestToken = HashSha256(request.Token);
        var storedToken = await _resetTokensCollection
            .Find(t => t.Token == hashedRequestToken && !t.IsUsed && !t.IsRevoked)
            .FirstOrDefaultAsync();

        if (storedToken == null)
            return ApiResponse<object>.Fail(Cfg.Messages.ResetTokenInvalid);

        if (storedToken.ExpiresAt < DateTime.UtcNow)
        {
            storedToken.IsRevoked = true;
            storedToken.RevokedAt = DateTime.UtcNow;
            await _resetTokensCollection.ReplaceOneAsync(t => t.Id == storedToken.Id, storedToken);
            return ApiResponse<object>.Fail(Cfg.Messages.ResetTokenExpired);
        }

        var passwordError = ValidatePassword(request.NewPassword);
        if (passwordError != null)
            return ApiResponse<object>.Fail(passwordError);

        var user = await _usersCollection
            .Find(u => u.Id == storedToken.UserId && u.IsActive)
            .FirstOrDefaultAsync();

        if (user == null)
            return ApiResponse<object>.Fail(Cfg.Messages.UserNotFoundOrInactive);

        // Check password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            foreach (var oldHash in user.PasswordHistory)
            {
                if (_hasher.VerifySecure(request.NewPassword, oldHash, user.PasswordSalt))
                    return ApiResponse<object>.Fail(
                        string.Format(Cfg.Messages.PasswordHistoryDuplicate, Cfg.PasswordPolicy.PasswordHistoryCount));
            }
        }

        // Update password PBKDF-SHA
        var (resetHash, resetSalt) = _hasher.HashSecure(request.NewPassword);
        user.PasswordHash = resetHash;
        user.PasswordSalt = resetSalt;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.LoginFailedCount = 0;
        user.IsLocked = false;
        user.LockedAt = null;
        user.LockedBy = null;
        user.UpdatedAt = DateTime.UtcNow;

        // Password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            user.PasswordHistory.Add(resetHash);
            var keep = Cfg.PasswordPolicy.PasswordHistoryCount;
            if (user.PasswordHistory.Count > keep)
                user.PasswordHistory = user.PasswordHistory
                    .Skip(user.PasswordHistory.Count - keep).ToList();
        }

        await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);

        storedToken.IsUsed = true;
        storedToken.UsedAt = DateTime.UtcNow;
        await _resetTokensCollection.ReplaceOneAsync(t => t.Id == storedToken.Id, storedToken);

        // Revoke all sessions & refresh tokens
        await _sessionsCollection.UpdateManyAsync(
            s => s.UserId == user.Id && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));
        await _refreshTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsRevoked,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditPasswordChanged, Cfg.Messages.AuditDescPasswordResetViaToken, Cfg.Messages.AuditSeveritySuccess);

        return ApiResponse<object>.Ok(new { message = Cfg.Messages.PasswordResetSuccess });
    }


    // CHANGE PASSWORD (User, knows old password) + Password History
    public async Task<ApiResponse<object>> ChangePasswordAsync(string userId, string oldPassword, string newPassword)
    {
        var user = await _usersCollection.Find(u => u.Id == userId && u.IsActive).FirstOrDefaultAsync();
        if (user == null)
            return ApiResponse<object>.Fail(Cfg.Messages.UserNotFoundEng);

        // Verify old password (รองรับทั้ง secure PBKDF และ legacy HMACSHA)
        bool oldPasswordCorrect;
        if (!string.IsNullOrEmpty(user.PasswordSalt))
            oldPasswordCorrect = _hasher.VerifySecure(oldPassword, user.PasswordHash, user.PasswordSalt);
        else
            oldPasswordCorrect = _hasher.VerifyLegacy(oldPassword, user.PasswordHash, user.Username);

        if (!oldPasswordCorrect)
            return ApiResponse<object>.Fail(Cfg.Messages.ChangePasswordCurrentIncorrect);

        var passwordError = ValidatePassword(newPassword);
        if (passwordError != null)
            return ApiResponse<object>.Fail(passwordError);

        // Check password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            foreach (var oldHash in user.PasswordHistory)
            {
                if (_hasher.VerifySecure(newPassword, oldHash, user.PasswordSalt))
                    return ApiResponse<object>.Fail(
                        string.Format(Cfg.Messages.PasswordHistoryDuplicate, Cfg.PasswordPolicy.PasswordHistoryCount));
            }
        }

        // Hash with PBKDF-SHA
        var (newHash, newSalt) = _hasher.HashSecure(newPassword);
        user.PasswordHash = newHash;
        user.PasswordSalt = newSalt;
        user.PasswordChangedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        // Password history
        if (Cfg.PasswordPolicy.EnablePasswordHistory)
        {
            user.PasswordHistory.Add(newHash);
            var keep = Cfg.PasswordPolicy.PasswordHistoryCount;
            if (user.PasswordHistory.Count > keep)
                user.PasswordHistory = user.PasswordHistory
                    .Skip(user.PasswordHistory.Count - keep).ToList();
        }

        await _usersCollection.ReplaceOneAsync(u => u.Id == user.Id, user);
        await WriteAuditLog(user.Username, "", "", "",
            Cfg.Messages.AuditPasswordChanged, Cfg.Messages.AuditDescUserChangedPassword, Cfg.Messages.AuditSeveritySuccess);

        // Revoke all sessions & refresh tokens
        await _refreshTokensCollection.UpdateManyAsync(
            t => t.UserId == user.Id && !t.IsRevoked,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));
        await _sessionsCollection.UpdateManyAsync(
            s => s.UserId == user.Id && s.IsActive,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));

        return ApiResponse<object>.Ok(new { message = Cfg.Messages.PasswordChangedSuccess });
    }

    // SESSION MANAGEMENT
    public async Task<ApiResponse<List<SessionDto>>> GetActiveSessionsAsync(string userId)
    {
        var sessions = await _sessionsCollection
            .Find(s => s.UserId == userId && s.IsActive && s.ExpireTime > DateTime.UtcNow)
            .SortByDescending(s => s.LastActivity)
            .ToListAsync();

        var dtos = sessions.Select(s => new SessionDto
        {
            SessionId = s.SessionId,
            LoginTime = s.LoginTime,
            LastActivity = s.LastActivity,
            Browser = s.Browser,
            Device = s.Device,
            Ip = s.IP
        }).ToList();

        return ApiResponse<List<SessionDto>>.Ok(dtos);
    }

    public async Task<ApiResponse<object>> RevokeSessionAsync(string userId, string sessionId)
    {
        var session = await _sessionsCollection
            .Find(s => s.UserId == userId && s.SessionId == sessionId && s.IsActive)
            .FirstOrDefaultAsync();

        if (session is null)
            return ApiResponse<object>.Fail(Cfg.Messages.SessionNotFound);

        await _sessionsCollection.UpdateOneAsync(
            s => s.SessionId == sessionId,
            Builders<UserSession>.Update.Set(s => s.IsActive, false));

        await _refreshTokensCollection.UpdateOneAsync(
            t => t.Token == session.RefreshToken,
            Builders<RefreshToken>.Update.Set(t => t.IsRevoked, true));

        await WriteAuditLog(session.Username, session.IP ?? "", session.Browser ?? "", session.Device ?? "",
            Cfg.Messages.AuditRevokeSession, string.Format(Cfg.Messages.AuditDescRevokeSessionId, sessionId, session.Username), Cfg.Messages.AuditSeverityInfo);

        return ApiResponse<object>.Ok(new { success = true });
    }

    // JWT TOKEN GENERATION
    // sessionId ถูกผูกเป็น JTI claim token เก่าจะถูกเตะทันทีเมื่อมี session ใหม่ (single-session enforcement)
    private (string token, long expiresIn) GenerateJwtToken(User user, string? sessionId = null)
    {
        var jwt = Cfg.Jwt;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey));
        var algorithm = jwt.Algorithm switch
        {
            "HmacSha256" => SecurityAlgorithms.HmacSha256,
            "HmacSha384" => SecurityAlgorithms.HmacSha384,
            "HmacSha512" => SecurityAlgorithms.HmacSha512,
            _ => SecurityAlgorithms.HmacSha256
        };
        var credentials = new SigningCredentials(key, algorithm);

        var now = DateTime.UtcNow;
        var expiry = now.AddMinutes(jwt.AccessTokenExpiryMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
            new Claim(ClaimTypes.Role, user.PermissionId),
            new Claim("departmentCode", user.DepartmentCode),
            new Claim("noEmail", string.IsNullOrEmpty(user.Email) ? "true" : "false"),
            new Claim(JwtRegisteredClaimNames.Jti, sessionId ?? Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: expiry,
            notBefore: now,
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
        var expiresIn = (long)(expiry - now).TotalSeconds;

        return (tokenString, expiresIn);
    }

    private async Task<string> GenerateAndStoreRefreshToken(User user)
    {
        var jwt = Cfg.Jwt;
        var tokenBytes = RandomNumberGenerator.GetBytes(64);
        var tokenString = Convert.ToBase64String(tokenBytes);
        var hashedToken = HashSha256(tokenString);

        var refreshToken = new RefreshToken
        {
            Token = tokenString,
            UserId = user.Id ?? string.Empty,
            Username = user.Username,
            ExpiresAt = DateTime.UtcNow.AddDays(jwt.RefreshTokenExpiryDays),
            CreatedAt = DateTime.UtcNow,
            IsRevoked = false
        };

        await _refreshTokensCollection.InsertOneAsync(refreshToken);
        return tokenString;
    }

    // USERNAME / PASSWORD VALIDATION
    private string? ValidateUsername(string username)
    {
        var policy = Cfg.UsernamePolicy;

        if (string.IsNullOrWhiteSpace(username))
            return Cfg.Messages.UsernameRequired;

        username = username.Trim();

        if (username.Length < policy.MinLength)
            return string.Format(Cfg.Messages.UsernameMinLength, policy.MinLength);

        if (username.Length > policy.MaxLength)
            return string.Format(Cfg.Messages.UsernameMaxLength, policy.MaxLength);

        // Check reserved words (case-insensitive)
        var reserved = policy.ReservedWords.Select(w => w.ToLowerInvariant());
        var compare = policy.CaseInsensitive ? username.ToLowerInvariant() : username;
        if (reserved.Contains(compare))
            return Cfg.Messages.UsernameReserved;

        if (!policy.AllowSpace && username.Contains(' '))
            return Cfg.Messages.UsernameNoSpace;

        // Check for emoji
        if (ContainsEmoji(username))
            return Cfg.Messages.UsernameNoEmoji;

        // Default: A-Z, a-z, -, and allowed special chars only
        var allowedPattern = $"^[A-Za-z0-9{Regex.Escape(policy.AllowedSpecialChars)}]+$";
        if (!Regex.IsMatch(username, allowedPattern))
            return string.Format(Cfg.Messages.UsernameAllowedChars, policy.AllowedSpecialChars);

        return null;
    }

    private string? ValidatePassword(string password)
    {
        var policy = Cfg.PasswordPolicy;

        if (string.IsNullOrEmpty(password))
            return Cfg.Messages.PasswordRequired;

        if (password.Length < policy.MinLength)
            return string.Format(Cfg.Messages.PasswordMinLength, policy.MinLength);

        if (password.Length > policy.MaxLength)
            return string.Format(Cfg.Messages.PasswordMaxLength, policy.MaxLength);

        if (policy.RequireUppercase && !password.Any(char.IsUpper))
            return Cfg.Messages.PasswordRequireUppercase;

        if (policy.RequireLowercase && !password.Any(char.IsLower))
            return Cfg.Messages.PasswordRequireLowercase;

        if (policy.RequireDigit && !password.Any(char.IsDigit))
            return Cfg.Messages.PasswordRequireDigit;

        if (policy.RequireSpecialChar)
        {
            var specialChars = @"!@#$%^&*()_+-=[]{}|;:',.<>?/~`";
            if (!password.Any(c => specialChars.Contains(c)))
                return Cfg.Messages.PasswordRequireSpecialChar;
        }

        return null;
    }

    private static bool ContainsEmoji(string text)
    {
        foreach (var c in text)
        {
            if (char.IsHighSurrogate(c))
                return true;
        }
        return false;
    }

    // Email format validation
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

    // MAPPING
    private UserProfile MapToProfile(User user, string accessToken)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(accessToken);

        return new UserProfile
        {
            Sub = user.Id ?? string.Empty,
            Iss = Cfg.Jwt.Issuer,
            Aud = Cfg.Jwt.Audience,
            Exp = ((DateTimeOffset)jwtToken.ValidTo).ToUnixTimeSeconds(),
            Iat = ((DateTimeOffset)jwtToken.ValidFrom).ToUnixTimeSeconds(),
            Username = user.Username,
            Name = user.FullName,
            Email = user.Email ?? string.Empty,
            PermissionId = user.PermissionId,
            NoEmail = string.IsNullOrEmpty(user.Email),
            DepartmentCode = user.DepartmentCode
        };
    }

    private static UserResponse MapToUserResponse(User user) => new()
    {
        Id = user.Id ?? string.Empty,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        PermissionId = user.PermissionId,
        DepartmentCode = user.DepartmentCode,
        IsActive = user.IsActive,
        LoginFailedCount = user.LoginFailedCount,
        IsLocked = user.IsLocked,
        LockedAt = user.LockedAt,
        LockedBy = user.LockedBy,
        LastFailedLogin = user.LastFailedLogin,
        LastLoginAt = user.LastLoginAt,
        PasswordChangedAt = user.PasswordChangedAt,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };

    // HASH HELPERS
    private static string HashSha256(string token)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }


    // AUDIT LOG

    private async Task WriteAuditLog(string userSystem, string ip, string browser, string device,
        string action, string description, string severity)
    {
        try
        {
            var log = new AuditLog
            {
                timestamp = DateTime.UtcNow,
                userSystem = userSystem,
                actionPerformed = action,
                resourceAsset = Cfg.Audit.ResourceName,
                result = severity == Cfg.Messages.AuditSeveritySuccess ? Cfg.Messages.AuditResultSuccess : Cfg.Messages.AuditResultFailed,
                severity = severity,
                ipLocation = ip,
                notes = $"[{device}/{browser}] {description}"
            };
            await _auditLogCollection.InsertOneAsync(log);
        }
        catch
        {
            // Fail silently audit should never break auth
        }
    }
}
