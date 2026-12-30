using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNet.SignalR;
using Microsoft.AspNet.SignalR.Hubs;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// Configuration extensions for wiring ABP into ASP.NET SignalR 2 and OWIN.
/// </summary>
public static class AbpSignalRExtensions
{
    private static readonly object SyncRoot = new object();
    private static ConditionalWeakTable<IServiceProvider, object> _configuredProviders =
        new ConditionalWeakTable<IServiceProvider, object>();

    public static HubConfiguration UseAbp(
        this HubConfiguration config,
        IServiceProvider serviceProvider)
    {
        Check.NotNull(config, nameof(config));
        Check.NotNull(serviceProvider, nameof(serviceProvider));

        var resolver = config.Resolver ?? GlobalHost.DependencyResolver;
        resolver.Register(
            typeof(IHubActivator),
            () => serviceProvider.GetRequiredService<AbpSignalRHubActivator>()
        );
        resolver.Register(
            typeof(IUserIdProvider),
            () => serviceProvider.GetRequiredService<AbpSignalRUserIdProvider>()
        );
        config.Resolver = resolver;

        lock (SyncRoot)
        {
            if (!_configuredProviders.TryGetValue(serviceProvider, out _))
            {
                GlobalHost.HubPipeline.AddModule(
                    serviceProvider.GetRequiredService<AbpSignalRHubPipelineModule>()
                );
                _configuredProviders.Add(serviceProvider, new object());
            }
        }

        return config;
    }

    /// <summary>
    /// Clears global SignalR pipeline state. Intended for tests only, since SignalR's
    /// <see cref="GlobalHost.HubPipeline"/> is process-wide.
    /// </summary>
    internal static void ResetForTests()
    {
        lock (SyncRoot)
        {
            _configuredProviders = new ConditionalWeakTable<IServiceProvider, object>();

            var hubPipeline = GlobalHost.HubPipeline;
            var modulesField = hubPipeline.GetType().GetField(
                "_modules",
                BindingFlags.Instance | BindingFlags.NonPublic
            );
            var modules = modulesField?.GetValue(hubPipeline);
            modules?.GetType().GetMethod("Clear")?.Invoke(modules, null);
        }
    }

    public static IAppBuilder UseAbpSignalR(
        this IAppBuilder app,
        HubConfiguration? config = null)
    {
        Check.NotNull(app, nameof(app));

        if (!app.Properties.TryGetValue(AbpOwinBootstrapper.AppBuilderPropertyKey, out var value) ||
            value is not AbpOwinBootstrapper bootstrapper ||
            !bootstrapper.IsInitialized)
        {
            var current = AbpOwinBootstrapper.Current;
            if (current == null || !current.IsInitialized)
            {
                throw new AbpInitializationException(
                    "ABP has not been initialized. Call app.UseAbp<TStartupModule>() or app.UseAbp() before UseAbpSignalR()."
                );
            }

            bootstrapper = current;
        }

        var hubConfig = config ?? new HubConfiguration();
        hubConfig.UseAbp(bootstrapper.ServiceProvider);
        return app.MapSignalR(hubConfig);
    }
}
