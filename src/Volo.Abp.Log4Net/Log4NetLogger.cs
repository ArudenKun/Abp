using System;
using log4net;
using log4net.Core;
using log4net.Repository;
using Microsoft.Extensions.Logging;

namespace Volo.Abp.Log4Net;

/// <summary>
/// Adapts a log4net logger to <see cref="Microsoft.Extensions.Logging.ILogger"/>.
/// </summary>
public class Log4NetLogger : Microsoft.Extensions.Logging.ILogger
{
    private readonly ILog _log;

    public string CategoryName { get; }

    public ILoggerRepository Repository { get; }

    public Log4NetLogger(ILoggerRepository repository, string repositoryName, string categoryName)
    {
        Repository = Check.NotNull(repository, nameof(repository));
        CategoryName = Check.NotNullOrWhiteSpace(categoryName, nameof(categoryName));
        _log = LogManager.GetLogger(repositoryName, categoryName);
    }

    public Log4NetLogger(ILoggerRepository repository, string categoryName)
        : this(repository, repository.Name, categoryName) { }

    public bool IsEnabled(LogLevel logLevel)
    {
        var level = MapLogLevel(logLevel);
        return level != null && _log.Logger.IsEnabledFor(level);
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string>? formatter
    )
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var level = MapLogLevel(logLevel);
        if (level == null)
        {
            return;
        }

        var message =
            formatter != null ? formatter(state, exception) : state?.ToString() ?? string.Empty;

        _log.Logger.Log(typeof(Log4NetLogger), level, message, exception);
    }

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        return NullScope.Instance;
    }

    protected static Level? MapLogLevel(LogLevel logLevel)
    {
        switch (logLevel)
        {
            case LogLevel.Trace:
                return Level.Trace;
            case LogLevel.Debug:
                return Level.Debug;
            case LogLevel.Information:
                return Level.Info;
            case LogLevel.Warning:
                return Level.Warn;
            case LogLevel.Error:
                return Level.Error;
            case LogLevel.Critical:
                return Level.Fatal;
            default:
                return null;
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new NullScope();

        public void Dispose() { }
    }
}
