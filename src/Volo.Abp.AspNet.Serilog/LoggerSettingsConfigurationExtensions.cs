// Adapted from Serilog.Extensions.Hosting 11.0.1.
using System;
using Serilog.Configuration;
using Serilog.Extensions.Hosting;

namespace Serilog;

/// <summary>
/// Extends <see cref="LoggerSettingsConfiguration"/> with methods for consuming host services.
/// </summary>
public static class LoggerSettingsConfigurationExtensions
{
    /// <summary>
    /// Configure the logger using components from the <paramref name="services"/>. If present, the logger will
    /// receive implementations/instances of <see cref="Core.LoggingLevelSwitch"/>,
    /// <see cref="Core.IDestructuringPolicy"/>, <see cref="Core.ILogEventFilter"/>,
    /// <see cref="Core.ILogEventEnricher"/>, <see cref="Core.ILogEventSink"/>, and
    /// <see cref="ILoggerSettings"/>.
    /// </summary>
    /// <param name="loggerSettingsConfiguration">The <c>ReadFrom</c> configuration object.</param>
    /// <param name="services">A <see cref="IServiceProvider"/> from which services will be requested.</param>
    /// <returns>A <see cref="LoggerConfiguration"/> to support method chaining.</returns>
    public static LoggerConfiguration Services(
        this LoggerSettingsConfiguration loggerSettingsConfiguration,
        IServiceProvider services)
    {
        if (loggerSettingsConfiguration == null)
        {
            throw new ArgumentNullException(nameof(loggerSettingsConfiguration));
        }

        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        return loggerSettingsConfiguration.Settings(new InjectedLoggerSettings(services));
    }
}
