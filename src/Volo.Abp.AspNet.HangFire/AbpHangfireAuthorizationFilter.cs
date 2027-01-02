using System.Security.Claims;
using System.Threading.Tasks;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.Hangfire;

/// <summary>
/// Authorizes Hangfire Dashboard requests using the current OWIN principal and ABP
/// authorization services. Requests are evaluated in the ABP request service scope
/// established by <c>UseAbp()</c>.
/// </summary>
public class AbpHangfireAuthorizationFilter : IDashboardAsyncAuthorizationFilter
{
    private readonly bool _enableTenant;
    private readonly AuthorizationPolicyBuilder _policyBuilder;

    public virtual AuthorizationPolicyBuilder PolicyBuilder => _policyBuilder;

    public AbpHangfireAuthorizationFilter(
        bool enableTenant = false,
        string? requiredPermissionName = null,
        params string[]? requiredRoleNames
    )
    {
        _enableTenant = enableTenant;
        _policyBuilder = new AuthorizationPolicyBuilder().RequireAuthenticatedUser();

        if (!string.IsNullOrWhiteSpace(requiredPermissionName))
        {
            _policyBuilder.Requirements.Add(new PermissionRequirement(requiredPermissionName!));
        }

        if (requiredRoleNames != null)
        {
            foreach (var roleName in requiredRoleNames)
            {
                if (!string.IsNullOrWhiteSpace(roleName))
                {
                    _policyBuilder.RequireRole(roleName);
                }
            }
        }
    }

    public virtual async Task<bool> AuthorizeAsync(DashboardContext context)
    {
        Check.NotNull(context, nameof(context));

        var environment = context.GetOwinEnvironment();
        var owinContext = new OwinContext(environment);
        var services = owinContext.GetAbpRequestServices();

        if (services.GetRequiredService<ICurrentTenant>().IsAvailable && !_enableTenant)
        {
            return false;
        }

        var user = owinContext.Request.User as ClaimsPrincipal;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var authorizationService = services.GetRequiredService<IAuthorizationService>();
        var result = await authorizationService
            .AuthorizeAsync(user, resource: null, _policyBuilder.Build().Requirements)
            .ConfigureAwait(false);

        return result.Succeeded;
    }
}
