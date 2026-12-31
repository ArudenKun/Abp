using Volo.Abp.BackgroundWorkers;
using System;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.BackgroundWorkers.Hangfire;

[DependsOn(
    typeof(AbpBackgroundWorkersModule),
    typeof(AbpHangfireModule)
)]
public class AbpBackgroundWorkersHangfireModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton(typeof(HangfirePeriodicBackgroundWorkerAdapter<>));
    }

    public override void OnPreApplicationInitialization(ApplicationInitializationContext context)
    {
        if (!context.ServiceProvider.GetRequiredService<IOptions<AbpBackgroundWorkerOptions>>().Value.IsEnabled)
        {
            var options = context.ServiceProvider.GetRequiredService<IOptions<AbpHangfireOptions>>().Value;

            // Ensure the storage is resolved before disabling the server so the
            // global Hangfire configuration is still initialized.
            context.ServiceProvider.GetRequiredService<JobStorage>();

            options.BackgroundJobServerFactory = _ => null;
        }

        context.ServiceProvider.GetRequiredService<HangfireBackgroundWorkerManager>().Initialize();
    }
}
