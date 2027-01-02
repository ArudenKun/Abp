using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.AspNetCore;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.AspNet.Auditing;
using Volo.Abp.AspNet.MultiTenancy;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.AspNet.Threading;
using Volo.Abp.AspNet.WebClientInfo;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Json.Newtonsoft;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security;
using Volo.Abp.Security.Claims;
using Volo.Abp.Threading;
using Volo.Abp.Tracing;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet;

/// <summary>
/// Shared ASP.NET (OWIN / .NET Framework 4.8) integration module.
/// Configures the OWIN aware accessors, tenant resolvers, culture resolution, exception status mapping,
/// auditing contributor and JSON serialization used by the MVC 5, Web API 2 and SignalR 2 packages.
/// </summary>
[DependsOn(
    typeof(AbpAutofacModule),
    typeof(AbpSecurityModule),
    typeof(AbpMultiTenancyModule),
    typeof(AbpLocalizationModule),
    typeof(AbpExceptionHandlingModule),
    typeof(AbpValidationModule),
    typeof(AbpAuthorizationModule),
    typeof(AbpAuditingModule),
    typeof(AbpUnitOfWorkModule),
    typeof(AbpJsonNewtonsoftModule),
    typeof(AbpAspNetCoreAbstractionsModule)
    )]
public class AbpAspNetModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        // Autofac is the default service provider for the ASP.NET integration so Castle
        // proxies and interception (for example UoW/audit/validation interceptors) work
        // out of the box. Respect an explicitly registered service provider factory.
        if (!context.Services.Any(descriptor =>
            descriptor.ServiceType.IsGenericType &&
            descriptor.ServiceType.GetGenericTypeDefinition() == typeof(IServiceProviderFactory<>)))
        {
            context.Services.AddAutofacServiceProviderFactory();
        }
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        // OWIN aware accessors replace the framework defaults.
        services.Replace(ServiceDescriptor.Singleton<IOwinContextAccessor, OwinContextAccessor>());
        services.Replace(ServiceDescriptor.Singleton<IClientScopeServiceProviderAccessor, OwinClientScopeServiceProviderAccessor>());
        services.Replace(ServiceDescriptor.Singleton<ICurrentPrincipalAccessor, OwinCurrentPrincipalAccessor>());
        services.Replace(ServiceDescriptor.Transient<IWebClientInfoProvider, OwinWebClientInfoProvider>());
        services.Replace(ServiceDescriptor.Transient<ICancellationTokenProvider, OwinCancellationTokenProvider>());
        services.TryAddSingleton<IAbpAntiForgeryManager, AbpAntiForgeryManager>();
        services.TryAddSingleton<ICorrelationIdProvider, DefaultCorrelationIdProvider>();

        Configure<AbpTenantResolveOptions>(options =>
        {
            // AbpMultiTenancyModule inserts CurrentUserTenantResolveContributor at index 0.
            // Web resolvers are appended in the modern ASP.NET Core order so an authenticated
            // user's tenant keeps precedence and query string/route values override headers/cookies.
            AddTenantResolverIfNotExists(options, new QueryStringTenantResolveContributor());
            AddTenantResolverIfNotExists(options, new RouteTenantResolveContributor());
            AddTenantResolverIfNotExists(options, new HttpHeaderTenantResolveContributor());
            AddTenantResolverIfNotExists(options, new HttpCookieTenantResolveContributor());
            AddTenantResolverIfNotExists(options, new DomainTenantResolveContributor());
        });

        Configure<AbpAuditingOptions>(options =>
        {
            if (!options.Contributors.Any(c => c is OwinAuditLogContributor))
            {
                options.Contributors.Add(new OwinAuditLogContributor());
            }
        });
    }

    private static void AddTenantResolverIfNotExists(AbpTenantResolveOptions options, ITenantResolveContributor contributor)
    {
        if (options.TenantResolvers.All(r => r.GetType() != contributor.GetType()))
        {
            options.TenantResolvers.Add(contributor);
        }
    }
}
