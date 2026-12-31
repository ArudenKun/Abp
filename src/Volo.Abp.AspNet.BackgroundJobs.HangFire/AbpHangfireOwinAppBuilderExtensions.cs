using Volo.Abp.BackgroundJobs;
using System;
using Hangfire;
using Hangfire.Dashboard;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.BackgroundJobs.Hangfire;

public static class AbpHangfireOwinAppBuilderExtensions
{
    /// <summary>
    /// Maps the Hangfire Dashboard into the OWIN pipeline using ABP dashboard options
    /// (job display names) and the current application's <see cref="JobStorage"/>.
    /// Register it after <c>app.UseAbp()</c> so dashboard requests run inside the ABP
    /// request scope.
    /// </summary>
    public static IAppBuilder UseAbpHangfireDashboard(
        this IAppBuilder app,
        string pathMatch = "/hangfire",
        Action<DashboardOptions>? configure = null,
        JobStorage? storage = null
    )
    {
        Check.NotNull(app, nameof(app));
        Check.NotNullOrWhiteSpace(pathMatch, nameof(pathMatch));

        var serviceProvider = GetServiceProvider(app);
        var options = serviceProvider.GetRequiredService<AbpDashboardOptionsProvider>().Get();
        configure?.Invoke(options);

        var resolvedStorage = storage ?? serviceProvider.GetRequiredService<JobStorage>();

        return global::Hangfire.AppBuilderExtensions.UseHangfireDashboard(
            app,
            pathMatch,
            options,
            resolvedStorage
        );
    }

    private static IServiceProvider GetServiceProvider(IAppBuilder app)
    {
        if (
            app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value)
            && value is AbpOwinBootstrapper bootstrapper
        )
        {
            return bootstrapper.ServiceProvider;
        }

        var current = AbpOwinBootstrapper.Current;
        if (current != null && current.IsInitialized)
        {
            return current.ServiceProvider;
        }

        throw new AbpException(
            "ABP has not been initialized for this OWIN application. "
                + "Call app.UseAbp() before app.UseAbpHangfireDashboard()."
        );
    }
}
