using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace api.Middleware;

/// <summary>
/// Middleware สำหรับตรวจสอบ CSRF token สำหรับ state-changing requests (POST/PUT/DELETE)
/// </summary>
public class CsrfValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CsrfValidationMiddleware> _logger;

    public CsrfValidationMiddleware(RequestDelegate next, ILogger<CsrfValidationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // ข้าม GET, HEAD, OPTIONS requests
        if (HttpMethods.IsGet(context.Request.Method) ||
            HttpMethods.IsHead(context.Request.Method) ||
            HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // ข้าม auth endpoints ที่ไม่ต้องการ CSRF protection
        var path = context.Request.Path.Value?.ToLower() ?? "";
        if (path.StartsWith("/api/auth2/") && 
            (path.Contains("/login") || path.Contains("/register") || 
             path.Contains("/forgot-password") || path.Contains("/reset")))
        {
            await _next(context);
            return;
        }

        // ตรวจสอบ CSRF token สำหรับ authenticated requests
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var csrfTokenFromCookie = context.Request.Cookies["csrf_token"];
            var csrfTokenFromHeader = context.Request.Headers["X-CSRF-Token"].FirstOrDefault();

            // ถ้าไม่มี CSRF token ใน cookie หรือ header → อนุญาตให้ผ่าน (backward compatibility)
            // แต่ log warning เพื่อติดตาม
            if (string.IsNullOrEmpty(csrfTokenFromCookie) || string.IsNullOrEmpty(csrfTokenFromHeader))
            {
                _logger.LogWarning("CSRF token missing for authenticated request: {Path}", path);
                // อนุญาตให้ผ่านแต่ log warning
                await _next(context);
                return;
            }

            // ตรวจสอบว่า token ตรงกันหรือไม่
            if (!string.Equals(csrfTokenFromCookie, csrfTokenFromHeader, StringComparison.Ordinal))
            {
                _logger.LogWarning("CSRF token mismatch for request: {Path}", path);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"success\":false,\"message\":\"CSRF token validation failed\"}");
                return;
            }
        }

        await _next(context);
    }
}
