using api.Models;

namespace api.Interfaces;

public interface IUserService
{
    Task<(List<UserResponse> Users, long Total)> GetAllAsync(string? permissionFilter = null, int page = 1, int limit = 20, string? keyword = null, string? department = null, bool? isActive = null);
    Task<UserResponse?> GetByIdAsync(string id);
    Task<UserResponse> CreateAsync(CreateUserRequest request);
    Task<UserResponse?> UpdateAsync(string id, UpdateUserRequest request);
    Task<UserResponse?> UpdatePermissionAsync(string id, UpdateUserPermissionRequest request);
    Task<UserResponse?> UpdateStatusAsync(string id, UpdateUserStatusRequest request);
    Task<bool> DeleteAsync(string id);
}
