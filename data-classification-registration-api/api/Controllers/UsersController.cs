using api.Interfaces;
using api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using api.Config;
using Microsoft.Extensions.Options;
using System.Linq;
namespace api.Controllers;

/// GET /api/v/users ดู Users ทั้งหมด (Admin) ?permission=&page=&limit=
/// GET /api/v/users/me ดู Profile + Permission keys ของตัวเอง
/// GET /api/v/users/{id} ดู User เดียว
/// POST /api/v/users สร้าง User ใหม่
/// PUT /api/v/users/{id} แก้ไขข้อมูล User
/// PATCH /api/v/users/{id}/permission เปลี่ยน Permission Profile
/// PATCH /api/v/users/{id}/status เปิด/ปิดผู้ใช้
/// DELETE /api/v/users/{id} Soft delete
[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IPermissionService _permissionService;
    private readonly AuthOptions _authOptions;

    public UsersController(IUserService userService, IPermissionService permissionService, IOptions<AuthOptions> authOptions)
    {
        _userService = userService;
        _permissionService = permissionService;
        _authOptions = authOptions.Value;
    }

    private bool IsAdmin() =>
        _authOptions.SuperAdminRoles.Any(role => User.IsInRole(role));

    private string? GetCurrentUserRole() =>
        User.FindFirstValue(ClaimTypes.Role);

    private string? GetCurrentUserId() =>
        User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub");

    /// GET /api/v/users ดู Users ทั้งหมด (Admin) ?permission=Maker&keyword=john&department=HR&isActive=true&page=&limit=
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? permission,
        [FromQuery] string? keyword,
        [FromQuery] string? department,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 20)
    {
        if (!IsAdmin())
            return Forbid();

        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);

        var (users, total) = await _userService.GetAllAsync(permission, page, limit, keyword, department, isActive);
        return Ok(new { success = true, data = users, meta = new { page, limit, total } });
    }

    /// GET /api/v/users/me Profile + Permission keys ของตัวเอง
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return Unauthorized(new { success = false, error = new { code = "NO_TOKEN", message = _authOptions.Messages.UserIdNotFoundInToken } });

        var user = await _userService.GetByIdAsync(userId);
        if (user == null)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

        // ดึง permission keys ของ profile ที่ user สังกัด
        var permProfile = await _permissionService.GetByNameAsync(user.PermissionId);
        var permissions = permProfile?.Keys ?? new Dictionary<string, bool>();

        return Ok(new { success = true, data = new { user, permissions } });
    }

    /// GET /api/v/users/{id} ดู User
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var currentUserId = GetCurrentUserId();
        if (!IsAdmin() && currentUserId != id)
            return Forbid();

        var user = await _userService.GetByIdAsync(id);
        if (user == null)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

        return Ok(new { success = true, data = user });
    }

    /// POST /api/v/users สร้าง User ใหม่
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        if (!IsAdmin())
        {
            var userRole = GetCurrentUserRole();
            if (string.IsNullOrEmpty(userRole))
                return Unauthorized(new { success = false, error = new { code = "NO_ROLE", message = _authOptions.Messages.RoleNotFoundInToken } });

            var canRegisterKey = _authOptions.PermissionKeys.FirstOrDefault(k => k == "canRegisterUser") ?? "canRegisterUser";
            var hasPermission = await _permissionService.UserHasPermissionAsync(userRole, canRegisterKey);
            if (!hasPermission)
                return StatusCode(403, new { success = false, error = new { code = "FORBIDDEN", message = _authOptions.Messages.UserCreateNoPermission } });
        }

        try
        {
            var user = await _userService.CreateAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = user.Id }, new { success = true, data = user });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { success = false, error = new { code = "CONFLICT", message = ex.Message } });
        }
    }

    /// PUT /api/v/users/{id} แก้ไขข้อมูล User (Admin)
    [HttpPut("{id}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateUserRequest request)
    {
        try
        {
            var user = await _userService.UpdateAsync(id, request);
            if (user == null)
                return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

            return Ok(new { success = true, data = user });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { success = false, error = new { code = "CONFLICT", message = ex.Message } });
        }
    }

    /// PATCH /api/v/users/{id}/permission เปลี่ยน Permission Profile (Admin)
    [HttpPatch("{id}/permission")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> UpdatePermission(string id, [FromBody] UpdateUserPermissionRequest request)
    {
        try
        {
            var user = await _userService.UpdatePermissionAsync(id, request);
            if (user == null)
                return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

            return Ok(new { success = true, data = user });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, error = new { code = "INVALID_PERMISSION", message = ex.Message } });
        }
    }

    /// PATCH /api/v/users/{id}/status เปิด/ปิดผู้ใช้ (Admin)
    [HttpPatch("{id}/status")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateUserStatusRequest request)
    {
        var user = await _userService.UpdateStatusAsync(id, request);
        if (user == null)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

        return Ok(new { success = true, data = user });
    }

    /// DELETE /api/v/users/{id} Soft delete (Admin)
    [HttpDelete("{id}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Delete(string id)
    {
        var deleted = await _userService.DeleteAsync(id);
        if (!deleted)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = _authOptions.Messages.UserNotFound } });

        return Ok(new { success = true, data = new { message = _authOptions.Messages.UserDeletedSuccess } });
    }
}
