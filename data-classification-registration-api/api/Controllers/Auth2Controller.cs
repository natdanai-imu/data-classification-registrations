using api.Interfaces;
using api.Models;
using api.Config;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using api.Dtos.Auth;
using Microsoft.Extensions.Options;

namespace api.Controllers
{
    [ApiController]
    [Route("api/auth2")]
    public class Auth2Controller : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IPermissionService _permissionService;
        private readonly AuthOptions _authOptions;

        public Auth2Controller(IAuthService authService, IPermissionService permissionService, IOptions<AuthOptions> authOptions)
        {
            _authService = authService;
            _permissionService = permissionService;
            _authOptions = authOptions.Value;
        }

        // Helpers

        /// หลัง UseForwardedHeaders middleware จะใช้ RemoteIpAddress ที่ผ่าน trusted proxy check ()
        private string? GetIpAddress() =>
            HttpContext.Connection.RemoteIpAddress?.ToString();

        private string? GetUserAgent() =>
            Request.Headers["User-Agent"].FirstOrDefault();

        private string? GetCurrentUserId() =>
            User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        private string? GetCurrentUserRole() =>
            User.FindFirstValue(ClaimTypes.Role);

        /// ตรวจสอบว่า role ของ user อยู่ใน SuperAdminRoles config หรือไม่
        private bool IsAdmin() =>
            _authOptions.SuperAdminRoles.Any(role => User.IsInRole(role));

        // Login
        [HttpPost("login")]
        [EnableRateLimiting("LoginPolicy")]
        [ProducesResponseType(typeof(LoginResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(423)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { message = _authOptions.Messages.LoginMissingFields });
            }

            var result = await _authService.LoginAsync(
                request,
                ip: GetIpAddress(),
                browser: GetUserAgent());

            if (!result.Success)
            {
                if (result.ErrorCode == "LOCKED")
                    return StatusCode(423, new { message = result.Message });
                return Unauthorized(new { message = result.Message ?? _authOptions.Messages.LoginInvalidCredentialsShort });
            }

            return Ok(result.Data);
        }

        // Refresh Token
        [HttpPost("refresh")]
        [EnableRateLimiting("RefreshPolicy")]
        [ProducesResponseType(typeof(RefreshResponse), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return BadRequest(new { message = _authOptions.Messages.RefreshMissingToken });
            }

            var result = await _authService.RefreshTokenAsync(request);

            if (!result.Success)
            {
                return Unauthorized(new { message = result.Message ?? _authOptions.Messages.RefreshInvalidToken });
            }

            return Ok(result.Data);
        }

        // Logout
        [HttpPost("logout")]
        [EnableRateLimiting("RefreshPolicy")] // safeguard brute-force
        [ProducesResponseType(200)]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest? request)
        {
            if (string.IsNullOrWhiteSpace(request?.RefreshToken))
                return Ok(new { success = true });

            await _authService.LogoutAsync(request.RefreshToken);

            return Ok(new { success = true, message = _authOptions.Messages.LogoutSuccessMsg });
        }

        // Register
        [HttpPost("register")]
        [EnableRateLimiting("RegisterPolicy")]
        [Authorize]
        [ProducesResponseType(201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(403)]
        public async Task<IActionResult> Register([FromBody] RegisterUserRequest request)
        {
            var userRole = GetCurrentUserRole();
            if (string.IsNullOrEmpty(userRole))
                return Unauthorized(new { success = false, message = _authOptions.Messages.RoleNotFoundInToken });

            var isAdmin = IsAdmin();
            if (!isAdmin)
            {
                var profile = await _permissionService.GetByNameAsync(userRole);
                var canRegisterKey = _authOptions.PermissionKeys
                    .FirstOrDefault(k => k == "canRegisterUser") ?? "canRegisterUser";
                var hasPermission = profile?.Keys?.GetValueOrDefault(canRegisterKey, false) ?? false;
                if (!hasPermission)
                    return StatusCode(403, new { success = false, message = string.Format(_authOptions.Messages.NoPermissionRegister, canRegisterKey) });
            }

            var result = await _authService.RegisterUserAsync(request);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return CreatedAtAction(nameof(Register), new { username = request.Username }, new { success = true, data = result.Data });
        }

        // Unlock user (Admin)
        [HttpPost("unlock/{userId}")]
        [Authorize(Policy = "SuperAdmin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> UnlockUser(string userId)
        {
            var adminUsername = User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
            var result = await _authService.UnlockUserAsync(userId, adminUsername);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        // Lock user (Admin)
        [HttpPost("lock/{userId}")]
        [Authorize(Policy = "SuperAdmin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> LockUser(string userId)
        {
            var adminUsername = User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
            var result = await _authService.LockUserAsync(userId, adminUsername);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        // Forgot password
        [HttpPost("forgot-password")]
        [EnableRateLimiting("LoginPolicy")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            var result = await _authService.ForgotPasswordAsync(request);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        // Force reset password (Admin)
        [HttpPost("force-reset-password")]
        [Authorize(Policy = "SuperAdmin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ForceResetPassword([FromBody] ForceResetPasswordRequest request)
        {
            var adminUsername = User.FindFirstValue(ClaimTypes.Name) ?? "Unknown";
            var result = await _authService.ForceResetPasswordAsync(request, adminUsername);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, data = result.Data });
        }

        // Reset password by username (Direct, no email/token) — for web forgot-password flow
        [HttpPost("reset-by-username")]
        [EnableRateLimiting("ResetPasswordPolicy")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(429)]
        public async Task<IActionResult> ResetPasswordByUsername([FromBody] ResetByUsernameRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Username) || string.IsNullOrWhiteSpace(request?.NewPassword))
                return BadRequest(new { success = false, message = _authOptions.Messages.ResetMissingFields });

            var result = await _authService.ResetPasswordByUsernameAsync(request);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Data });
        }

        // Reset password with token
        [HttpPost("reset-password")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { success = false, message = _authOptions.Messages.ResetMissingFields });

            var result = await _authService.ResetPasswordWithTokenAsync(request);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Data });
        }

        // Change password
        [HttpPost("change-password")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { success = false, message = _authOptions.Messages.UserIdNotFoundInToken });

            if (string.IsNullOrWhiteSpace(request.OldPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest(new { success = false, message = _authOptions.Messages.ChangePasswordMissingFields });

            var result = await _authService.ChangePasswordAsync(userId, request.OldPassword, request.NewPassword);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(new { success = true, message = result.Data });
        }

        // Active sessions
        [HttpGet("sessions")]
        [Authorize]
        [ProducesResponseType(200)]
        public async Task<IActionResult> GetMySessions()
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { success = false, message = _authOptions.Messages.UserIdNotFoundInToken });

            var result = await _authService.GetActiveSessionsAsync(userId);
            return Ok(result);
        }

        // CSRF Token - Generate token สำหรับป้องกัน CSRF attacks
        [HttpGet("csrf-token")]
        [ProducesResponseType(200)]
        public IActionResult GetCsrfToken()
        {
            var token = Guid.NewGuid().ToString("N");
            var response = new
            {
                success = true,
                token = token,
                expiresAt = DateTime.UtcNow.AddHours(1)
            };

            // Set cookie สำหรับ CSRF token
            Response.Cookies.Append("csrf_token", token, new CookieOptions
            {
                HttpOnly = false, // ต้องอ่านได้จาก JavaScript
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                Expires = DateTimeOffset.UtcNow.AddHours(1)
            });

            return Ok(response);
        }

        // Revoke session
        [HttpDelete("sessions/{sessionId}")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> RevokeSession(string sessionId)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Unauthorized(new { success = false, message = _authOptions.Messages.UserIdNotFoundInToken });

            var result = await _authService.RevokeSessionAsync(userId, sessionId);
            if (!result.Success)
                return NotFound(new { success = false, message = result.Message });

            return Ok(new { success = true, message = _authOptions.Messages.SessionRevoked });
        }
    }

    // Additional Request DTOs

    public class LogoutRequest
    {
        public string? RefreshToken { get; set; }
    }

    public class ChangePasswordRequest
    {
        public required string OldPassword { get; set; }
        public required string NewPassword { get; set; }
    }
}
