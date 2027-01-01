// Adapted from Serilog.Extensions.Hosting 11.0.1.
using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog.Extensions.Hosting;
using Serilog.Extensions.Logging;

namespace Serilog;

/// <summary>
/// Extends <see cref="IServiceCollection"/> with Serilog configuration methods.
/// Mirrors the <c>Serilog.Extensions.Hosting</c> <c>AddSerilog</c> extensions so
/// ASP.NET (.NET Framework) applications do not need the Hosting package.
/// </summary>
public static class SerilogServiceCollectionExtensions
{
    private sealed class RegisteredLogger
    {
        public RegisteredLogger(ILogger logger)
        {
            Logger = logger;
        }

        public ILogger Logger { get; }
    }

    /// <summary>
    /// Sets Serilog as the logging provider.
    /// </summary>
    /// <param name="collection">The service collection to use.</param>
    /// <param name="logger">The Serilog logger; if not supplied, the static <see cref="Log"/> will be used.</param>
    /// <param name="dispose">When <c>true</c>, dispose <paramref name="logger"/> when the framework disposes the provider.</param>
    /// <param name="providers">A <see cref="LoggerProviderCollection"/> registered in the Serilog pipeline using
    /// <c>WriteTo.Providers()</c>, enabling other <see cref="ILoggerProvider"/>s to receive events.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddSerilog(
        this IServiceCollection collection,
        ILogger? logger = null,
        bool dispose = false,
        LoggerProviderCollection? providers = null)
    {
        if (collection == null)
        {
            throw new ArgumentNullException(nameof(collection));
        }

        if (providers != null)
        {
            collection.AddSingleton<ILoggerFactory>(services =>
            {
                var factory = new SerilogLoggerFactory(logger, dispose, providers);

                foreach (var provider in services.GetServices<ILoggerProvider>())
                {
                    factory.AddProvider(provider);
                }

                return factory;
            });
        }
        else
        {
            collection.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(logger, dispose));
        }

        if (logger != null)
        {
            collection.AddSingleton(logger);
            collection.AddSingleton(new RegisteredLogger(logger));
        }

        return collection;
    }

    /// <summary>Sets Serilog as the logging provider.</summary>
    /// <param name="collection">The service collection to use.</param>
    /// <param name="configureLogger">The delegate for configuring the <see cref="LoggerConfiguration"/>.</param>
    /// <param name="preserveStaticLogger">Indicates whether to preserve the value of <see cref="Log.Logger"/>.</param>
    /// <param name="writeToProviders">When <c>true</c>, write events to all registered <see cref="ILoggerProvider"/>s too.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddSerilog(
        this IServiceCollection collection,
        Action<LoggerConfiguration> configureLogger,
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

        return AddSerilog(
            collection,
            (_, loggerConfiguration) => configureLogger(loggerConfiguration),
            preserveStaticLogger,
            writeToProviders
        );
    }

    /// <summary>Sets Serilog as the logging provider.</summary>
    /// <param name="collection">The service collection to use.</param>
    /// <param name="configureLogger">The delegate for configuring the <see cref="LoggerConfiguration"/>.</param>
    /// <param name="preserveStaticLogger">Indicates whether to preserve the value of <see cref="Log.Logger"/>.</param>
    /// <param name="writeToProviders">When <c>true</c>, write events to all registered <see cref="ILoggerProvider"/>s too.</param>
    /// <returns>The service collection.</returns>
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

        LoggerProviderCollection? loggerProviders = null;
        if (writeToProviders)
        {
            loggerProviders = new LoggerProviderCollection();
        }

        collection.AddSingleton(services =>
        {
            var loggerConfiguration = new LoggerConfiguration();

            if (loggerProviders != null)
            {
                loggerConfiguration.WriteTo.Providers(loggerProviders);
            }

            configureLogger(services, loggerConfiguration);
            return new RegisteredLogger(loggerConfiguration.CreateLogger());
        });

        collection.AddSingleton<ILogger>(services =>
        {
            // Using the NullEnricher prevents Serilog from disposing the root
            // pipeline when the wrapper logger is disposed by the container.
            var logger = services.GetRequiredService<RegisteredLogger>().Logger;
            return logger.ForContext(new NullEnricher());
        });

        collection.AddSingleton<ILoggerFactory>(services =>
        {
            var logger = services.GetRequiredService<RegisteredLogger>().Logger;

            ILogger? registeredLogger = null;
            if (preserveStaticLogger)
            {
                registeredLogger = logger;
            }
            else
            {
                // Passing a null logger to SerilogLoggerFactory results in disposal
                // via Log.CloseAndFlush(), which replaces the static logger.
                Log.Logger = logger;
            }

            var factory = new SerilogLoggerFactory(
                registeredLogger,
                dispose: true,
                providerCollection: loggerProviders
            );

            if (writeToProviders)
            {
                foreach (var provider in services.GetServices<ILoggerProvider>())
                {
                    factory.AddProvider(provider);
                }
            }

            return factory;
        });

        return collection;
    }
}
