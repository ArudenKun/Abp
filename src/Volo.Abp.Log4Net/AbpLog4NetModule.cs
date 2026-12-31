using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Volo.Abp.Modularity;

namespace Volo.Abp.Log4Net;

/// <summary>
/// log4net integration module. Registers a log4net-backed <see cref="ILoggerProvider"/>
/// with Microsoft.Extensions.Logging / ABP logging.
/// </summary>
public class AbpLog4NetModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpLog4Net();
    }
}

public static class AbpLog4NetServiceCollectionExtensions
{
    public static IServiceCollection AddAbpLog4Net(
        this IServiceCollection services,
        System.Action<AbpLog4NetOptions>? configure = null)
    {
        Check.NotNull(services, nameof(services));

        if (configure != null)
        {
            services.Configure(configure);
        }

        services.AddLogging();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<ILoggerProvider, Log4NetLoggerProvider>()
        );

        return services;
    }
}
