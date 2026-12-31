using System;
using System.Collections.Generic;
using System.Linq;
using Hangfire;
using Hangfire.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Volo.Abp.AspNet.Hangfire;

public static class AbpHangfireServiceCollectionExtensions
{
    /// <summary>
    /// Registers Hangfire services without depending on Hangfire.AspNetCore.
    /// The <see cref="IGlobalConfiguration"/> wraps Hangfire's static
    /// <see cref="GlobalConfiguration.Configuration"/> and executes all registered
    /// configuration actions plus logging/activator integration when resolved.
    /// </summary>
    public static IServiceCollection AddAbpHangfire(
        this IServiceCollection services,
        Action<IGlobalConfiguration>? configure = null
    )
    {
        return AddAbpHangfireCore(
            services,
            configure == null ? null : (_, configuration) => configure(configuration)
        );
    }

    /// <summary>
    /// Registers Hangfire services and configures the global Hangfire configuration
    /// with access to the application's <see cref="IServiceProvider"/> at resolution time.
    /// Multiple calls are composed in registration order.
    /// </summary>
    public static IServiceCollection AddAbpHangfire(
        this IServiceCollection services,
        Action<IServiceProvider, IGlobalConfiguration> configure
    )
    {
        Check.NotNull(configure, nameof(configure));

        return AddAbpHangfireCore(services, configure);
    }

    private static IServiceCollection AddAbpHangfireCore(
        IServiceCollection services,
        Action<IServiceProvider, IGlobalConfiguration>? configure
    )
    {
        Check.NotNull(services, nameof(services));

        var actions = services
            .Select(descriptor => descriptor.ImplementationInstance)
            .OfType<AbpHangfireConfigurationActions>()
            .FirstOrDefault();

        if (actions == null)
        {
            actions = new AbpHangfireConfigurationActions();
            services.AddSingleton(actions);
        }

        if (configure != null)
        {
            actions.Add(configure);
        }

        services.TryAddSingleton<IGlobalConfiguration>(serviceProvider =>
        {
            var configuration = GlobalConfiguration.Configuration;

            var loggerFactory = serviceProvider.GetService<ILoggerFactory>();
            if (loggerFactory != null)
            {
                configuration.UseLogProvider(new AbpHangfireLogProvider(loggerFactory));
            }

            var serviceScopeFactory = serviceProvider.GetService<IServiceScopeFactory>();
            if (serviceScopeFactory != null)
            {
                configuration.UseActivator(
                    new AbpHangfireJobActivator(serviceScopeFactory, serviceProvider)
                );
            }

            serviceProvider
                .GetRequiredService<AbpHangfireConfigurationActions>()
                .Configure(serviceProvider, configuration);

            return configuration;
        });

        services.TryAddSingleton<IJobFilterProvider>(_ => JobFilterProviders.Providers);
        services.TryAddSingleton<ITimeZoneResolver, DefaultTimeZoneResolver>();

        // Resolve IGlobalConfiguration first so pre-configured
        // configuration.UseStorage(...) / UseActivator(...) actions have already
        // populated the corresponding Hangfire static Current properties.
        services.TryAddSingleton<JobStorage>(serviceProvider =>
        {
            serviceProvider.GetRequiredService<IGlobalConfiguration>();
            return JobStorage.Current;
        });

        services.TryAddSingleton<JobActivator>(serviceProvider =>
        {
            serviceProvider.GetRequiredService<IGlobalConfiguration>();
            return JobActivator.Current;
        });

        return services;
    }

    private sealed class AbpHangfireConfigurationActions
    {
        private readonly List<Action<IServiceProvider, IGlobalConfiguration>> _actions = new();

        public void Add(Action<IServiceProvider, IGlobalConfiguration> action)
        {
            _actions.Add(action);
        }

        public void Configure(
            IServiceProvider serviceProvider,
            IGlobalConfiguration configuration
        )
        {
            foreach (var action in _actions)
            {
                action(serviceProvider, configuration);
            }
        }
    }
}
