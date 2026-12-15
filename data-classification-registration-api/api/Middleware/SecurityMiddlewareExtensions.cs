using api.Config;
using System.Threading.RateLimiting;

namespace api.Middleware;

/// Extension methods to configure rate limiting, security headers, and CORS
public static class SecurityMiddlewareExtensions
{
    /// Add rate limiting policies for auth endpoints config-driven
    public static IServiceCollection AddAuthRateLimiting(
        this IServiceCollection services,
        RateLimitingOptions config)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy("LoginPolicy", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: GetClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = config.LoginMaxRequests,
                        Window = TimeSpan.FromSeconds(config.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy("RegisterPolicy", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: GetClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = config.RegisterMaxRequests,
                        Window = TimeSpan.FromSeconds(config.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy("RefreshPolicy", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: GetClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = config.RefreshMaxRequests,
                        Window = TimeSpan.FromSeconds(config.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            // ResetPasswordPolicy - จำกัดการรีเซ็ตรหัสผ่านเพื่อป้องกัน abuse
            options.AddPolicy("ResetPasswordPolicy", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: GetClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 3, // 3 ครั้งต่อ window
                        Window = TimeSpan.FromSeconds(config.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            // Global policy ใช้ค่าเดียวกับ WindowSeconds แต่คนละ limit
            options.AddPolicy("GlobalPolicy", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: GetClientKey(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = config.GlobalMaxRequests,
                        Window = TimeSpan.FromSeconds(config.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));
        });

        return services;
    }

    private static string GetClientKey(HttpContext context)
    {
        // หลัง UseForwardedHeaders middleware จะใช้ RemoteIpAddress ที่ผ่าน trusted proxy check
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    /// Add security headers middleware ใช้ SecurityHeadersMiddleware แทน inline
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        app.UseMiddleware<SecurityHeadersMiddleware>();
        return app;
    }

    /// Configure CORS with specific allowed origins from config
    public static IServiceCollection AddRestrictedCors(
        this IServiceCollection services,
        string[] allowedOrigins)
    {
        services.AddCors(options =>
        {
            if (allowedOrigins.Length == 0 || (allowedOrigins.Length == 1 && allowedOrigins[0] == "*"))
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            }
            else
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            }
        });

        return services;
    }
}
