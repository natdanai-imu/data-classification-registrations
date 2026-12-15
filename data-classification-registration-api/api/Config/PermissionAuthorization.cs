using api.Config;
using api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace api.Config
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
    public class HasPermissionAttribute : AuthorizeAttribute
    {
        public HasPermissionAttribute(string permissionKey) : base(policy: permissionKey)
        {
        }
    }

    /// Requirement สำหรับ dynamic permission check (ใช้กับ HasPermissionAttribute)
    public class PermissionRequirement : IAuthorizationRequirement
    {
        public string PermissionKey { get; }
        public PermissionRequirement(string permissionKey)
        {
            PermissionKey = permissionKey;
        }
    }

    /// AuthorizationHandler สำหรับ dynamic permission ตรวจสอบจาก Permission Profile ใน MongoDB
    /// Role ที่อยู่ใน Auth:SuperAdminRoles config จะ bypass ทันที (ผ่านทุก permission)
    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IPermissionService _permissionService;
        private readonly IOptions<AuthOptions> _authOptions;

        public PermissionAuthorizationHandler(IPermissionService permissionService, IOptions<AuthOptions> authOptions)
        {
            _permissionService = permissionService;
            _authOptions = authOptions;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            var user = context.User;
            if (user.Identity == null || !user.Identity.IsAuthenticated)
            {
                return;
            }

            var role = user.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(role))
            {
                return;
            }

            // Super Admin override อ่าน role list จาก config
            var superAdminRoles = _authOptions.Value.SuperAdminRoles;
            if (superAdminRoles.Any(r => role.Equals(r, StringComparison.OrdinalIgnoreCase)))
            {
                context.Succeed(requirement);
                return;
            }

            // Check dynamic permissions defined in database profile
            var hasPermission = await _permissionService.UserHasPermissionAsync(role, requirement.PermissionKey);
            if (hasPermission)
            {
                context.Succeed(requirement);
            }
        }
    }

    /// Marker requirement สำหรับ [Authorize(Policy = "SuperAdmin")]
    public class SuperAdminRequirement : IAuthorizationRequirement
    {
    }

    /// AuthorizationHandler สำหรับ SuperAdmin policy ตรวจสอบว่า role อยู่ใน Auth:SuperAdminRoles config
    /// ใช้กับ [Authorize(Policy = "SuperAdmin")] บน controller actions
    public class SuperAdminAuthorizationHandler : AuthorizationHandler<SuperAdminRequirement>
    {
        private readonly IOptions<AuthOptions> _authOptions;

        public SuperAdminAuthorizationHandler(IOptions<AuthOptions> authOptions)
        {
            _authOptions = authOptions;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SuperAdminRequirement requirement)
        {
            var user = context.User;
            if (user.Identity == null || !user.Identity.IsAuthenticated)
            {
                return Task.CompletedTask;
            }

            var role = user.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(role))
            {
                return Task.CompletedTask;
            }

            var superAdminRoles = _authOptions.Value.SuperAdminRoles;
            if (superAdminRoles.Any(r => role.Equals(r, StringComparison.OrdinalIgnoreCase)))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }

    /// Dynamic policy provider สร้าง PermissionRequirement สำหรับ policy name ใด ๆ
    /// และใช้ fallback สำหรับ policy "SuperAdmin"
    public class PermissionPolicyProvider : IAuthorizationPolicyProvider
    {
        private readonly DefaultAuthorizationPolicyProvider _fallbackProvider;

        public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
        {
            _fallbackProvider = new DefaultAuthorizationPolicyProvider(options);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallbackProvider.GetDefaultPolicyAsync();

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallbackProvider.GetFallbackPolicyAsync();

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            // SuperAdmin policy ใช้ SuperAdminRequirement แทน PermissionRequirement
            if (policyName == "SuperAdmin")
            {
                var policy = new AuthorizationPolicyBuilder()
                    .AddRequirements(new SuperAdminRequirement())
                    .Build();
                return Task.FromResult<AuthorizationPolicy?>(policy);
            }

            // Dynamically create a policy with a PermissionRequirement for any other policyName
            var permissionPolicy = new AuthorizationPolicyBuilder()
                .AddRequirements(new PermissionRequirement(policyName))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(permissionPolicy);
        }
    }
}
