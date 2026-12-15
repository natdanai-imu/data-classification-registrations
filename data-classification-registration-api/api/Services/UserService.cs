using api.Interfaces;
using api.Models;
using MongoDB.Driver;
using api.Config;
using Microsoft.Extensions.Options;

namespace api.Services;

public class UserService : IUserService
{
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Permission> _permissions;
    private readonly IPasswordHasher _hasher;
    private readonly AuthOptions _cfg;

    public UserService(IMongoDatabase database, IPasswordHasher hasher, IOptions<AuthOptions> authOptions)
    {
        _cfg = authOptions.Value;
        _users = database.GetCollection<User>(_cfg.CollectionNames.Users);
        _permissions = database.GetCollection<Permission>(_cfg.CollectionNames.Permissions);
        _hasher = hasher;
    }

    private static UserResponse MapToResponse(User user) => new()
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

    public async Task<(List<UserResponse> Users, long Total)> GetAllAsync(string? permissionFilter = null, int page = 1, int limit = 20, string? keyword = null, string? department = null, bool? isActive = null)
    {
        var filterBuilder = Builders<User>.Filter;
        var filters = new List<FilterDefinition<User>>();

        if (!string.IsNullOrEmpty(permissionFilter))
            filters.Add(filterBuilder.Eq(u => u.PermissionId, permissionFilter));

        if (!string.IsNullOrWhiteSpace(department))
            filters.Add(filterBuilder.Regex(u => u.DepartmentCode, new MongoDB.Bson.BsonRegularExpression(department.Trim(), "i")));

        if (isActive.HasValue)
            filters.Add(filterBuilder.Eq(u => u.IsActive, isActive.Value));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kwRegex = new MongoDB.Bson.BsonRegularExpression(keyword.Trim(), "i");
            filters.Add(filterBuilder.Or(
                filterBuilder.Regex(u => u.Username, kwRegex),
                filterBuilder.Regex(u => u.FullName, kwRegex),
                filterBuilder.Regex(u => u.Email, kwRegex)
            ));
        }

        var combinedFilter = filters.Count > 0 ? filterBuilder.And(filters) : filterBuilder.Empty;

        var total = await _users.CountDocumentsAsync(combinedFilter);
        var docs = await _users.Find(combinedFilter)
            .SortByDescending(u => u.CreatedAt)
            .Skip((page - 1) * limit)
            .Limit(limit)
            .ToListAsync();

        return (docs.Select(MapToResponse).ToList(), total);
    }

    public async Task<UserResponse?> GetByIdAsync(string id)
    {
        var user = await _users.Find(u => u.Id == id).FirstOrDefaultAsync();
        return user == null ? null : MapToResponse(user);
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request)
    {
        var permExists = await _permissions.Find(r => r.Name == request.PermissionId).AnyAsync();
        if (!permExists)
            throw new InvalidOperationException(string.Format(_cfg.Messages.UserPermProfileNotFound, request.PermissionId));

        var existing = await _users.Find(u => u.Username == request.Username).FirstOrDefaultAsync();
        if (existing != null)
            throw new InvalidOperationException(string.Format(_cfg.Messages.UsernameDuplicate, request.Username));

        if (!string.IsNullOrEmpty(request.Email))
        {
            var emailExists = await _users.Find(u => u.Email == request.Email).AnyAsync();
            if (emailExists)
                throw new InvalidOperationException(string.Format(_cfg.Messages.EmailDuplicate, request.Email));
        }

        // Hash with PBKDF-SHA (secure) ไม่ใช้ legacy hash
        var (hash, salt) = _hasher.HashSecure(request.Password);

        var user = new User
        {
            Username = request.Username,
            PasswordHash = hash,
            PasswordSalt = salt,
            FullName = request.FullName,
            Email = request.Email ?? string.Empty,
            PermissionId = request.PermissionId,
            DepartmentCode = request.DepartmentCode,
            IsActive = true,
            PasswordChangedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _users.InsertOneAsync(user);
        return MapToResponse(user);
    }

    public async Task<UserResponse?> UpdateAsync(string id, UpdateUserRequest request)
    {
        var user = await _users.Find(u => u.Id == id).FirstOrDefaultAsync();
        if (user == null) return null;

        if (request.FullName != null)
            user.FullName = request.FullName;
        if (request.Email != null)
        {
            var emailExists = await _users.Find(u => u.Email == request.Email && u.Id != id).AnyAsync();
            if (!string.IsNullOrEmpty(request.Email) && emailExists)
                throw new InvalidOperationException(string.Format(_cfg.Messages.EmailDuplicate, request.Email));
            user.Email = request.Email;
        }
        if (request.DepartmentCode != null)
            user.DepartmentCode = request.DepartmentCode;
        if (request.IsActive.HasValue)
            user.IsActive = request.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;
        await _users.ReplaceOneAsync(u => u.Id == id, user);
        return MapToResponse(user);
    }

    public async Task<UserResponse?> UpdatePermissionAsync(string id, UpdateUserPermissionRequest request)
    {
        var permExists = await _permissions.Find(r => r.Name == request.PermissionId).AnyAsync();
        if (!permExists)
            throw new InvalidOperationException(string.Format(_cfg.Messages.UserPermProfileNotFoundSimple, request.PermissionId));

        var user = await _users.Find(u => u.Id == id).FirstOrDefaultAsync();
        if (user == null) return null;

        user.PermissionId = request.PermissionId;
        user.UpdatedAt = DateTime.UtcNow;
        await _users.ReplaceOneAsync(u => u.Id == id, user);
        return MapToResponse(user);
    }

    public async Task<UserResponse?> UpdateStatusAsync(string id, UpdateUserStatusRequest request)
    {
        var user = await _users.Find(u => u.Id == id).FirstOrDefaultAsync();
        if (user == null) return null;

        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _users.ReplaceOneAsync(u => u.Id == id, user);
        return MapToResponse(user);
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _users.UpdateOneAsync(
            u => u.Id == id,
            Builders<User>.Update
                .Set(u => u.IsActive, false)
                .Set(u => u.UpdatedAt, DateTime.UtcNow)
        );
        return result.ModifiedCount > 0;
    }
}
