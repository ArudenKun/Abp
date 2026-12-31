using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.RealTime.Hubs;
using Volo.Abp.AspNet.RealTime.Notifications;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.RealTime;

[DependsOn(typeof(AbpAspNetSignalRModule))]
public class AbpAspNetRealTimeModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddSingleton<IOnlineClientStore, InMemoryOnlineClientStore>();
        services.TryAddSingleton<IOnlineClientManager, OnlineClientManager>();
        services.TryAddTransient<IOnlineClientInfoProvider, OnlineClientInfoProvider>();
        services.TryAddTransient<AbpCommonHub>();
        services.TryAddTransient<IRealTimeNotifier, SignalRRealTimeNotifier>();
    }
}
