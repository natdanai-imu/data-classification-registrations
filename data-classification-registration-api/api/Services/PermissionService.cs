using api.Interfaces;
using api.Models;
using MongoDB.Driver;

using api.Config;
using Microsoft.Extensions.Options;
namespace api.Services;

public class PermissionService : IPermissionService
{
    private readonly IMongoCollection<Permission> _permissions;
    private readonly IMongoCollection<User> _users;
    private readonly AuthOptions _cfg;

    public PermissionService(IMongoDatabase database, IOptions<AuthOptions> authOptions)
    {
        _cfg = authOptions.Value;
        _permissions = database.GetCollection<Permission>(_cfg.CollectionNames.Permissions);
        _users = database.GetCollection<User>(_cfg.CollectionNames.Users);

        var indexKeys = Builders<Permission>.IndexKeys.Ascending(r => r.Name);
        var indexOptions = new CreateIndexOptions { Unique = true };
        _permissions.Indexes.CreateOne(new CreateIndexModel<Permission>(indexKeys, indexOptions));
    }

    private async Task<PermissionResponse> MapToResponse(Permission perm)
    {
        var userCount = await _users.CountDocumentsAsync(u => u.PermissionId == perm.Name && u.IsActive);
        return new PermissionResponse
        {
            Id = perm.Id ?? string.Empty,
            Name = perm.Name,
            Description = perm.Description,
            IsSystemPermission = perm.IsSystemPermission,
            Keys = perm.Keys ?? new Dictionary<string, bool>(),
            UserCount = userCount,
            CreatedAt = perm.CreatedAt,
            UpdatedAt = perm.UpdatedAt
        };
    }

    public async Task<List<PermissionResponse>> GetAllAsync()
    {
        var docs = await _permissions.Find(_ => true).SortBy(r => r.Name).ToListAsync();
        var results = new List<PermissionResponse>();
        foreach (var doc in docs)
            results.Add(await MapToResponse(doc));
        return results;
    }

    public async Task<PermissionResponse?> GetByNameAsync(string name)
    {
        var doc = await _permissions.Find(r => r.Name == name).FirstOrDefaultAsync();
        return doc == null ? null : await MapToResponse(doc);
    }

    public async Task<Permission> CreateAsync(CreatePermissionRequest request)
    {
        var existing = await _permissions.Find(r => r.Name == request.Name).FirstOrDefaultAsync();
        if (existing != null)
            throw new InvalidOperationException(string.Format(_cfg.Messages.PermAlreadyExists, request.Name));

        var doc = new Permission
        {
            Name = request.Name,
            Description = request.Description ?? string.Empty,
            IsSystemPermission = request.IsSystemPermission,
            Keys = request.Keys ?? new Dictionary<string, bool>(), // Deny-by-Default
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _permissions.InsertOneAsync(doc);
        return doc;
    }

    public async Task<PermissionResponse?> UpdateAsync(string name, UpdatePermissionRequest request)
    {
        var existing = await _permissions.Find(r => r.Name == name).FirstOrDefaultAsync();
        if (existing == null) return null;

        foreach (var kvp in request.Keys)
        {
            existing.Keys[kvp.Key] = kvp.Value;
        }

        existing.UpdatedAt = DateTime.UtcNow;
        await _permissions.ReplaceOneAsync(r => r.Name == name, existing);
        return await MapToResponse(existing);
    }

    public async Task<bool> DeleteAsync(string name)
    {
        var perm = await _permissions.Find(r => r.Name == name).FirstOrDefaultAsync();
        if (perm == null) return false;

        if (perm.IsSystemPermission)
            throw new InvalidOperationException(string.Format(_cfg.Messages.PermCannotDeleteSystem, name));

        var userCount = await _users.CountDocumentsAsync(u => u.PermissionId == name && u.IsActive);
        if (userCount > 0)
            throw new InvalidOperationException(string.Format(_cfg.Messages.PermCannotDeleteInUse, name, userCount));

        var result = await _permissions.DeleteOneAsync(r => r.Name == name);
        return result.DeletedCount > 0;
    }

    public async Task<bool> UserHasPermissionAsync(string permissionId, string key)
    {
        var perm = await _permissions.Find(r => r.Name == permissionId).FirstOrDefaultAsync();
        return perm?.Keys?.GetValueOrDefault(key, false) ?? false;
    }
}
