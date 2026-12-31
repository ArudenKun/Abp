using System;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Hangfire;

[DependsOn(
    typeof(AbpAuthorizationAbstractionsModule),
    typeof(AbpAspNetOwinModule)
)]
public class AbpHangfireModule : AbpModule
{
    private AbpHangfireBackgroundJobServer? _backgroundJobServer;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var preActions = context.Services.GetPreConfigureActions<IGlobalConfiguration>();

        context.Services.AddAbpHangfire(configuration =>
        {
            preActions.Configure(configuration);
        });

        context.Services.AddSingleton(serviceProvider =>
            new AbpHangfireBackgroundJobServer(
                serviceProvider
                    .GetRequiredService<IOptions<AbpHangfireOptions>>()
                    .Value
                    .BackgroundJobServerFactory(serviceProvider)
            )
        );

        context.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<
                IPostConfigureOptions<AbpHangfireOptions>,
                AbpHangfireOptionsConfiguration
            >()
        );
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        _backgroundJobServer = context.ServiceProvider.GetRequiredService<AbpHangfireBackgroundJobServer>();
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        if (_backgroundJobServer?.HangfireJobServer != null)
        {
            _backgroundJobServer.HangfireJobServer.SendStop();
            _backgroundJobServer.HangfireJobServer.Dispose();
        }
    }
}
