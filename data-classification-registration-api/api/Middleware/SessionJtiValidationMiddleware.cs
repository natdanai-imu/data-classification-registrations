using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using api.Models;

namespace api.Middleware;

public sealed class SessionJtiValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMongoDatabase _database;
    private readonly ILogger<SessionJtiValidationMiddleware> _logger;
    private readonly string _sessionsCollectionName;

    public SessionJtiValidationMiddleware(
        RequestDelegate next,
        IMongoDatabase database,
        ILogger<SessionJtiValidationMiddleware> logger)
    {
        _next = next;
        _database = database;
        _logger = logger;
        // ชื่อ collection ต้องตรงกับ AuthOptions.CollectionNames.UserSessions (default: user_sessions)
        _sessionsCollectionName = "user_sessions";
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // ข้ามถ้าไม่มี Authorization header หรือไม่ใช่ Bearer
        var auth = context.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrWhiteSpace(auth) || !auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var token = auth["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            await _next(context);
            return;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            if (!handler.CanReadToken(token))
            {
                await _next(context);
                return;
            }

            var jwt = handler.ReadJwtToken(token);
            var jti = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti)?.Value;
            var sub = jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;

            // ไม่มี jti ปล่อยผ่าน (token เก่าที่อาจสร้างก่อนมี JTI binding จะไม่ถูกเตะทันที แต่หมดอายุตามปกติ)
            if (string.IsNullOrWhiteSpace(jti) || string.IsNullOrWhiteSpace(sub))
            {
                await _next(context);
                return;
            }

            // เช็คว่ามี session active ที่มี SessionId == jti และเป็นของ user นี้หรือไม่
            var sessions = _database.GetCollection<UserSession>(_sessionsCollectionName);
            var exists = await sessions.Find(s =>
                s.SessionId == jti && s.UserId == sub && s.IsActive).AnyAsync();

            if (!exists)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync("{\"success\":false,\"message\":\"Session นี้ไม่ได้ใช้งาน active อยู่ — อาจถูก logout หรือเข้าจากเครื่องอื่นแล้ว\"}");
                return;
            }
        }
        catch (Exception ex)
        {
            // Log error แต่ยังคง block request เพื่อความปลอดภัย
            _logger.LogError(ex, "SessionJtiValidation error for token");
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"success\":false,\"message\":\"การตรวจสอบ session ล้มเหลว\"}");
            return;
        }

        await _next(context);
    }
}
