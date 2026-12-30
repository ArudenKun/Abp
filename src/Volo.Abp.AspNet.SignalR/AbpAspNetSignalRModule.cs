using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.SignalR.DependencyInjection;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// ASP.NET SignalR 2 integration module for ABP on ASP.NET (.NET Framework 4.8).
/// </summary>
[DependsOn(typeof(AbpAspNetOwinModule))]
public class AbpAspNetSignalRModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddConventionalRegistrar(new AbpSignalRConventionalRegistrar());
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;
        services.TryAddSingleton<AbpSignalRHubActivator>();
        services.TryAddSingleton<AbpSignalRUserIdProvider>();
        services.TryAddSingleton<AbpSignalRHubPipelineModule>();
    }
}
