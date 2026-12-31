using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace Abp.AspNet.SampleApp;

/// <summary>
/// Local copy of the Serilog.Extensions.Hosting <c>IServiceCollection.AddSerilog</c>
/// overload that exposes the <see cref="IServiceProvider"/> to the logger configuration
/// callback. Implemented on top of Serilog.Extensions.Logging so the sample does not
/// need the Hosting package.
/// </summary>
public static class SampleSerilogServiceCollectionExtensions
{
    private sealed class RegisteredLogger
    {
        public Serilog.ILogger Logger { get; }

        public RegisteredLogger(Serilog.ILogger logger)
        {
            Logger = logger;
        }
    }

    public static IServiceCollection AddSerilog(
        this IServiceCollection collection,
        Action<LoggerConfiguration> configureLogger,
        bool preserveStaticLogger = false,
        bool writeToProviders = false)
    {
        if (configureLogger == null)
        {
            throw new ArgumentNullException(nameof(configureLogger));
        }

        return collection.AddSerilog(
            (_, loggerConfiguration) => configureLogger(loggerConfiguration),
            preserveStaticLogger,
            writeToProviders
        );
    }

    public static IServiceCollection AddSerilog(
        this IServiceCollection collection,
        Action<IServiceProvider, LoggerConfiguration> configureLogger,
        bool preserveStaticLogger = false,
        bool writeToProviders = false)
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        if (configureLogger == null)
        {
            throw new ArgumentNullException(nameof(configureLogger));
        }

        var loggerProviders = writeToProviders ? new LoggerProviderCollection() : null;

        collection.AddSingleton<RegisteredLogger>(serviceProvider =>
        {
            var loggerConfiguration = new LoggerConfiguration();

            if (loggerProviders != null)
            {
                loggerConfiguration.WriteTo.Providers(loggerProviders);
            }

            configureLogger(serviceProvider, loggerConfiguration);
            return new RegisteredLogger(loggerConfiguration.CreateLogger());
        });

        collection.AddSingleton<Serilog.ILogger>(serviceProvider =>
            serviceProvider.GetRequiredService<RegisteredLogger>().Logger
        );

        collection.AddSingleton<ILoggerFactory>(serviceProvider =>
        {
            var logger = serviceProvider.GetRequiredService<Serilog.ILogger>();

            if (!preserveStaticLogger)
            {
                Log.Logger = logger;
            }

            // The logger is a DI singleton, so the container disposes it.
            var loggerFactory = new SerilogLoggerFactory(
                logger,
                dispose: false,
                providerCollection: loggerProviders
            );

            if (writeToProviders)
            {
                foreach (var provider in serviceProvider.GetServices<ILoggerProvider>())
                {
                    loggerFactory.AddProvider(provider);
                }
            }

            return loggerFactory;
        });

        return collection;
    }
}
