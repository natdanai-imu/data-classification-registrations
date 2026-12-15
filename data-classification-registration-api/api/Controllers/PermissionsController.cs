using api.Interfaces;
using api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using api.Config;
using Microsoft.Extensions.Options;
using System.Linq;
namespace api.Controllers;

/// GET /api/v/permissions ดู Profiles ทั้งหมด (Admin)
/// GET /api/v/permissions/{name} ดู Profile เดียว
/// POST /api/v/permissions สร้าง Profile ใหม่ (Deny-by-Default)
/// PUT /api/v/permissions/{name} แก้ไข keys ของ Profile (merge)
/// DELETE /api/v/permissions/{name} ลบ Profile
[ApiController]
[Route("api/v1/permissions")]
[Authorize]
public class PermissionsController : ControllerBase
{
    private readonly IPermissionService _permissionService;
    private readonly AuthOptions _authOptions;

    public PermissionsController(IPermissionService permissionService, IOptions<AuthOptions> authOptions)
    {
        _permissionService = permissionService;
        _authOptions = authOptions.Value;
    }

    private bool IsAdmin() =>
        _authOptions.SuperAdminRoles.Any(role => User.IsInRole(role));

    private string? GetCurrentUserRole() =>
        User.FindFirstValue(ClaimTypes.Role);

    /// /api/v/permissions ดู Profiles ทั้งหมด (Admin)
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (!IsAdmin())
            return Forbid();

        var profiles = await _permissionService.GetAllAsync();
        return Ok(new { success = true, data = profiles });
    }

    /// /api/v/permissions/{name} ดู Profile เดียว
    [HttpGet("{name}")]
    public async Task<IActionResult> GetByName(string name)
    {
        var userRole = GetCurrentUserRole();
        if (string.IsNullOrEmpty(userRole))
            return Unauthorized(new { success = false, error = new { code = "NO_ROLE", message = _authOptions.Messages.RoleNotFoundInToken } });

        if (!IsAdmin() && !string.Equals(userRole, name, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        var profile = await _permissionService.GetByNameAsync(name);
        if (profile == null)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = string.Format(_authOptions.Messages.PermNotFound, name) } });

        return Ok(new { success = true, data = profile });
    }

    /// POST /api/v/permissions สร้าง Profile ใหม่ (Admin เท่านั้น)
    [HttpPost]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Create([FromBody] CreatePermissionRequest request)
    {
        try
        {
            var perm = await _permissionService.CreateAsync(request);
            return CreatedAtAction(nameof(GetByName), new { name = request.Name }, new { success = true, data = perm });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { success = false, error = new { code = "CONFLICT", message = ex.Message } });
        }
    }

    /// /api/v/permissions/{name} แก้ไข keys (Admin, merge)
    [HttpPut("{name}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Update(string name, [FromBody] UpdatePermissionRequest request)
    {
        var result = await _permissionService.UpdateAsync(name, request);
        if (result == null)
            return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = string.Format(_authOptions.Messages.PermProfileNotFound, name) } });

        return Ok(new { success = true, data = result });
    }

    /// /api/v/permissions/{name} ลบ Profile (Admin)
    [HttpDelete("{name}")]
    [Authorize(Policy = "SuperAdmin")]
    public async Task<IActionResult> Delete(string name)
    {
        try
        {
            var deleted = await _permissionService.DeleteAsync(name);
            if (!deleted)
                return NotFound(new { success = false, error = new { code = "NOT_FOUND", message = string.Format(_authOptions.Messages.PermProfileNotFound, name) } });

            return Ok(new { success = true, data = new { message = string.Format(_authOptions.Messages.PermDeleted, name) } });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, error = new { code = "IN_USE", message = ex.Message } });
        }
    }
}
