using Microsoft.Extensions.Configuration;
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
        context.Services.TryAddTransient<AbpOwinCorrelationIdMiddleware>();
        context.Services.TryAddTransient<AbpOwinMultiTenancyMiddleware>();
        context.Services.TryAddTransient<AbpOwinRequestLocalizationMiddleware>();
        context.Services.TryAddTransient<AbpOwinAuditingMiddleware>();
        context.Services.TryAddTransient<AbpOwinUnitOfWorkMiddleware>();
        context.Services.TryAddTransient<AbpOwinSecurityMiddleware>();
        context.Services.TryAddTransient<AbpOwinRateLimitingMiddleware>();
        context.Services.TryAddTransient<AbpOwinDynamicClaimsMiddleware>();

        context.Services
            .AddOptions<AbpAspNetSecurityOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                if (bool.TryParse(
                        configuration["Security:EnableSecurityHeaders"],
                        out var enableSecurityHeaders
                    ))
                {
                    options.EnableSecurityHeaders = enableSecurityHeaders;
                }

                if (bool.TryParse(
                        configuration["Security:EnableHttpsRedirection"],
                        out var enableHttpsRedirection
                    ))
                {
                    options.EnableHttpsRedirection = enableHttpsRedirection;
                }

                if (bool.TryParse(
                        configuration["Security:EnableHsts"],
                        out var enableHsts
                    ))
                {
                    options.EnableHsts = enableHsts;
                }

                if (int.TryParse(
                        configuration["Security:HstsMaxAgeSeconds"],
                        out var hstsMaxAgeSeconds
                    ))
                {
                    options.HstsMaxAgeSeconds = hstsMaxAgeSeconds;
                }

                if (int.TryParse(configuration["Security:HttpsPort"], out var httpsPort))
                {
                    options.HttpsPort = httpsPort;
                }

                if (bool.TryParse(
                        configuration["Security:TrustForwardedProtoHeader"],
                        out var trustForwardedProtoHeader
                    ))
                {
                    options.TrustForwardedProtoHeader = trustForwardedProtoHeader;
                }
            });
        context.Services.Replace(
            ServiceDescriptor.Singleton<ITenantResolveResultAccessor, OwinTenantResolveResultAccessor>()
        );
    }
}
