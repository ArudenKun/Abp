using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.MultiTenancy;
using Volo.Abp.AspNet.Owin.Middleware;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// OWIN integration module for ABP on ASP.NET (.NET Framework 4.8).
/// </summary>
[DependsOn(typeof(AbpAspNetModule))]
public class AbpAspNetOwinModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient<AbpOwinRequestScopeMiddleware>();
        context.Services.TryAddTransient<AbpOwinMultiTenancyMiddleware>();
        context.Services.TryAddTransient<AbpOwinRequestLocalizationMiddleware>();
        context.Services.TryAddTransient<AbpOwinAuditingMiddleware>();
        context.Services.TryAddTransient<AbpOwinUnitOfWorkMiddleware>();
        context.Services.TryAddTransient<AbpOwinSecurityMiddleware>();
        context.Services.TryAddTransient<AbpOwinRateLimitingMiddleware>();

        context.Services.Replace(
            ServiceDescriptor.Singleton<ITenantResolveResultAccessor, OwinTenantResolveResultAccessor>()
        );
    }
}
