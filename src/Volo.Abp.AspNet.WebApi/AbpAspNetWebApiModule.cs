using System.Web.Http.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Application;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.WebApi.Auditing;
using Volo.Abp.AspNet.WebApi.Authorization;
using Volo.Abp.AspNet.WebApi.Controllers;
using Volo.Abp.AspNet.WebApi.DependencyInjection;
using Volo.Abp.AspNet.WebApi.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.Features;
using Volo.Abp.AspNet.WebApi.Security.AntiForgery;
using Volo.Abp.AspNet.ProxyScripting;
using Volo.Abp.AspNet.WebApi.ProxyScripting;
using Volo.Abp.AspNet.WebApi.Uow;
using Volo.Abp.AspNet.WebApi.Validation;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.WebApi;

/// <summary>
/// ASP.NET Web API 2 integration module for ABP on ASP.NET (.NET Framework 4.8).
/// </summary>
[DependsOn(
    typeof(AbpAspNetOwinModule),
    typeof(AbpDddApplicationModule)
)]
public class AbpAspNetWebApiModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddConventionalRegistrar(new AbpWebApiConventionalRegistrar());
        context.Services.OnRegistered(registration =>
        {
            if (registration.ImplementationType != null &&
                typeof(IHttpController).IsAssignableFrom(registration.ImplementationType))
            {
                registration.Interceptors.Remove<FeatureInterceptor>();
                registration.Interceptors.Remove<GlobalFeatureInterceptor>();
            }
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddSingleton<AbpWebApiServiceProviderAccessor>();
        services.TryAddSingleton<AbpWebApiControllerActivator>();

        services.TryAddSingleton<AbpApiAuthorizeFilter>();
        services.TryAddSingleton<AbpApiFeatureFilter>();
        services.TryAddSingleton<AbpApiGlobalFeatureFilter>();
        services.TryAddSingleton<AbpApiAuditFilter>();
        services.TryAddSingleton<AbpApiExtraPropertiesFilter>();
        services.TryAddSingleton<AbpApiValidationFilter>();
        services.TryAddSingleton<AbpApiUowFilter>();
        services.TryAddSingleton<AbpApiExceptionFilter>();
        services.TryAddSingleton<AbpApiAntiForgeryFilter>();

        services.TryAddTransient<AbpApiErrorResultFactory>();
        services.TryAddTransient<IAbpApiModelStateValidator, AbpApiModelStateValidator>();

        services.TryAddSingleton<AbpWebApiClientProxyScriptProvider>();
        services.TryAddSingleton<IAbpClientProxyScriptProvider>(provider =>
            provider.GetRequiredService<AbpWebApiClientProxyScriptProvider>()
        );
        services.TryAddTransient<
            Volo.Abp.Http.Modeling.IApiDescriptionModelProvider,
            AbpWebApiApiDescriptionModelProvider
        >();
    }
}
