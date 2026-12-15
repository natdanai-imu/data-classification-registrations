using System;
using System.Collections.Generic;
using System.Text;
using api.Interfaces;
using api.Repositories;
using OfficeOpenXml;
using api.Services;
using MongoDB.Driver;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using NSwag;
using NSwag.Generation.Processors.Security;
using FluentValidation;
using FluentValidation.AspNetCore;
using MongoDB.Bson.Serialization.Conventions;
using api.Models;
using api.Middleware;
using api.Config;
using api.Startup;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;
using api.Dtos.Auth;

var builder = WebApplication.CreateBuilder(args);

// === การตั้งค่า Global (License & Encoding) ===
ExcelPackage.License.SetNonCommercialPersonal("DataClassificationProject");
System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

// . Unified Auth Config Binding + Validation
builder.Services
    .AddOptions<AuthOptions>()
    .Bind(builder.Configuration.GetSection(AuthOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();

// . SMTP Config
builder.Services.Configure<api.Config.SmtpConfig>(
    builder.Configuration.GetSection(api.Config.SmtpConfig.SectionName));

// MongoDB Conventions
var pack = new ConventionPack { new CamelCaseElementNameConvention() };
ConventionRegistry.Register("camelCaseConvention", pack, t => true);

// === CORS จำกัดเฉพาะ origin ของหน้าบ้าน (อ่านจาก Auth:Cors:AllowedOrigins) ===
var corsCfg = builder.Configuration.GetSection("Auth:Cors").Get<api.Config.CorsOptions>() ?? new api.Config.CorsOptions();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (corsCfg.AllowedOrigins.Count > 0)
        {
            policy.WithOrigins(corsCfg.AllowedOrigins.ToArray())
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            // ไม่มี config block ชัดเจน (ปลอดภัยกว่า AllowAnyOrigin)
            policy.WithOrigins("https://localhost")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

// Rate Limiting
var rateLimitConfig = builder.Configuration
    .GetSection("Auth:RateLimiting")
    .Get<api.Config.RateLimitingOptions>() ?? new api.Config.RateLimitingOptions();
builder.Services.AddAuthRateLimiting(rateLimitConfig);

// Services & Repositories
builder.Services.AddScoped<RegistrationRepository>();
builder.Services.AddScoped<IRegistrationRepository, RegistrationRepository>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IClassificationService, ClassificationService>();
builder.Services.AddScoped<IDestructionService, DestructionService>();
builder.Services.AddScoped<IDestructionRepository, DestructionRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IDocumentTypeService, DocumentTypeService>();
builder.Services.AddScoped<IMasterService, MasterService>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IDashboardService, DashboardService>();

// Auth Services
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddFluentValidationAutoValidation()
                .AddValidatorsFromAssemblyContaining<api.Validators.RegistrationValidator>();

builder.Services.AddSingleton<IMongoDatabase>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();

    var connectionString = configuration["MongoDbSettings:MongoDbConnection"]
        ?? throw new InvalidOperationException("MongoDbSettings:MongoDbConnection is not configured. Set via appsettings.json or ENV.");

    var databaseName = configuration["MongoDbSettings:DatabaseName"]
        ?? throw new InvalidOperationException("MongoDbSettings:DatabaseName is not configured. Set via appsettings.json or ENV.");

    var client = new MongoClient(connectionString);
    return client.GetDatabase(databaseName);
});

// . Background/Startup Services
builder.Services.AddHostedService<AuthIndexInitializer>();
builder.Services.AddHostedService<AuthSeedInitializer>();
builder.Services.AddHostedService<TokenCleanupHostedService>();

// . JWT Authentication
var jwtSection = builder.Configuration.GetSection("Auth:Jwt");
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
var jwtSecret = builder.Configuration["Auth:Jwt:SecretKey"]
    ?? throw new InvalidOperationException("Auth:Jwt:SecretKey is not configured. Set via ENV or user-secrets.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSecret)
        ),
        ClockSkew = TimeSpan.FromSeconds(jwtOptions.ClockSkewSeconds)
    };
});

// . Authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdmin", policy =>
        policy.AddRequirements(new SuperAdminRequirement()));
});
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, SuperAdminAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

// . HSTS
var httpsCfg = builder.Configuration.GetSection("Auth:Https").Get<HttpsOptions>() ?? new HttpsOptions();
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(httpsCfg.HstsMaxAgeDays);
    options.IncludeSubDomains = true;
});

// . Swagger / OpenAPI
builder.Services.AddOpenApiDocument(document =>
{
    document.Title = "DCR API v1";
    document.Version = "v1";
    document.Description = "DCR API";
    document.AddSecurity("Bearer", Enumerable.Empty<string>(),
        new OpenApiSecurityScheme
        {
            Type = OpenApiSecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste JWT token only (without Bearer)"
        });
    document.OperationProcessors.Add(
        new AspNetCoreOperationSecurityScopeProcessor("Bearer"));
    document.PostProcess = doc =>
    {
        foreach (var pair in doc.Components.Schemas)
        {
            var schema = pair.Value;
            foreach (var propPair in schema.Properties)
            {
                var property = propPair.Value;
                if (property.Type == NJsonSchema.JsonObjectType.String && property.Default == null)
                    property.Default = "";
            }
        }

        // ใช้ permission keys จาก config เป็น canonical list สำหรับ Swagger schema
        var knownKeys = builder.Configuration
            .GetSection("Auth:PermissionKeys")
            .Get<string[]>() ?? Array.Empty<string>();

        if (doc.Components.Schemas.TryGetValue("UpdatePermissionRequest", out var upSchema))
        {
            foreach (var kvp in upSchema.Properties)
            {
                if (!string.Equals(kvp.Key, "keys", StringComparison.OrdinalIgnoreCase))
                    continue;

                var keysSchema = kvp.Value;
                foreach (var key in knownKeys)
                {
                    keysSchema.Properties[key] = new NJsonSchema.JsonSchemaProperty
                    {
                        Type = NJsonSchema.JsonObjectType.Boolean,
                        Description = $"Permission: {key}"
                    };
                }
                keysSchema.AdditionalPropertiesSchema ??= new NJsonSchema.JsonSchema
                {
                    Type = NJsonSchema.JsonObjectType.Boolean,
                    Description = "Additional custom permission key"
                };
                break;
            }
        }
    };
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.Converters.Add(new api.Helpers.NullableDateTimeConverter());
        options.JsonSerializerOptions.Converters.Add(new api.Helpers.NullableIntConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });

var app = builder.Build();

// Trusted Proxy Middleware
var trustedProxyCfg = builder.Configuration.GetSection("Auth:TrustedProxies").Get<TrustedProxiesOptions>()
    ?? new TrustedProxiesOptions();
if (trustedProxyCfg.Enabled)
{
    app.UseForwardedHeaders();
}

// HTTPS Enforcement
if (httpsCfg.EnforceHttpsRedirect)
    app.UseHttpsRedirection();
app.UseHsts();

// Middleware Pipeline
app.UseOpenApi();
app.UseSwaggerUi(c => c.Path = "");
app.UseSecurityHeaders();
app.UseRateLimiter();
app.UseCors();
app.UseStaticFiles();
// CSRF Protection - ตรวจสอบ CSRF token สำหรับ state-changing requests
app.UseMiddleware<CsrfValidationMiddleware>();
// JTI/Session binding เตะ JWT เก่าทันทีเมื่อ session ถูกปิด (logout / login เครื่องใหม่)
app.UseMiddleware<SessionJtiValidationMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
