using System;
using Hangfire.Logging;
using Microsoft.Extensions.Logging;

namespace Volo.Abp.AspNet.Hangfire;

/// <summary>
/// Bridges Hangfire logging to Microsoft.Extensions.Logging.
/// </summary>
public class AbpHangfireLogProvider : ILogProvider
{
    private readonly ILoggerFactory _loggerFactory;

    public AbpHangfireLogProvider(ILoggerFactory loggerFactory)
    {
        _loggerFactory = Check.NotNull(loggerFactory, nameof(loggerFactory));
    }

    public ILog GetLogger(string name)
    {
        return new AbpHangfireLog(_loggerFactory.CreateLogger(name));
    }

    private sealed class AbpHangfireLog : ILog
    {
        private readonly ILogger _logger;

        public AbpHangfireLog(ILogger logger)
        {
            _logger = logger;
        }

        public bool Log(
            global::Hangfire.Logging.LogLevel logLevel,
            Func<string>? messageFunc,
            Exception? exception = null
        )
        {
            var level = ConvertLogLevel(logLevel);
            if (!_logger.IsEnabled(level))
            {
                return false;
            }

            if (messageFunc == null)
            {
                return true;
            }

            _logger.Log(level, 0, messageFunc(), exception, (message, _) => message);
            return true;
        }

        private static Microsoft.Extensions.Logging.LogLevel ConvertLogLevel(
            global::Hangfire.Logging.LogLevel logLevel
        )
        {
            switch (logLevel)
            {
                case global::Hangfire.Logging.LogLevel.Trace:
                    return Microsoft.Extensions.Logging.LogLevel.Trace;
                case global::Hangfire.Logging.LogLevel.Debug:
                    return Microsoft.Extensions.Logging.LogLevel.Debug;
                case global::Hangfire.Logging.LogLevel.Info:
                    return Microsoft.Extensions.Logging.LogLevel.Information;
                case global::Hangfire.Logging.LogLevel.Warn:
                    return Microsoft.Extensions.Logging.LogLevel.Warning;
                case global::Hangfire.Logging.LogLevel.Error:
                    return Microsoft.Extensions.Logging.LogLevel.Error;
                case global::Hangfire.Logging.LogLevel.Fatal:
                    return Microsoft.Extensions.Logging.LogLevel.Critical;
                default:
                    return Microsoft.Extensions.Logging.LogLevel.None;
            }
        }
    }
}
