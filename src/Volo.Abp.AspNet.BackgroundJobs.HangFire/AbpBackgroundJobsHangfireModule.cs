using Volo.Abp.BackgroundJobs;
using System;
using Hangfire;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.BackgroundJobs.Hangfire;

[DependsOn(
    typeof(AbpBackgroundJobsAbstractionsModule),
    typeof(AbpHangfireModule)
)]
public class AbpBackgroundJobsHangfireModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient(typeof(HangfireJobExecutionAdapter<>));

        context.Services.AddTransient(serviceProvider =>
            serviceProvider.GetRequiredService<AbpDashboardOptionsProvider>().Get()
        );
    }

    public override void OnPreApplicationInitialization(ApplicationInitializationContext context)
    {
        if (!context.ServiceProvider.GetRequiredService<IOptions<AbpBackgroundJobOptions>>().Value.IsJobExecutionEnabled)
        {
            var options = context.ServiceProvider.GetRequiredService<IOptions<AbpHangfireOptions>>().Value;

            // Ensure the storage is resolved before disabling the server so the
            // global Hangfire configuration is still initialized.
            context.ServiceProvider.GetRequiredService<JobStorage>();

            options.BackgroundJobServerFactory = _ => null;
        }
    }
}
