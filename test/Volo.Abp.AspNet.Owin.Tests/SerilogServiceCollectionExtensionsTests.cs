using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Xunit;
using ILogger = Serilog.ILogger;

namespace Volo.Abp.AspNet.Owin.Tests;

public class SerilogServiceCollectionExtensionsTests
{
    [Fact]
    public void AddSerilog_Should_Register_Configured_Logger_And_Factory()
    {
        var previousLogger = Log.Logger;
        var sink = new CollectingSink();
        var callbackServiceProvider = (IServiceProvider?)null;

        try
        {
            var services = new ServiceCollection();
            services.AddSerilog((serviceProvider, loggerConfiguration) =>
            {
                callbackServiceProvider = serviceProvider;
                loggerConfiguration
                    .MinimumLevel.Verbose()
                    .WriteTo.Sink(sink);
            });

            using var provider = services.BuildServiceProvider();

            var logger = provider.GetRequiredService<ILogger>();
            Assert.NotNull(callbackServiceProvider);
            logger.Information("hello {Name}", "world");

            var factory = provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>();
            factory.CreateLogger("Test").LogInformation("from microsoft logger");

            Assert.Equal(2, sink.Events.Count);
            Assert.Equal("hello \"world\"", sink.Events[0].RenderMessage());
            Assert.Equal("from microsoft logger", sink.Events[1].RenderMessage());
            Assert.NotSame(previousLogger, Log.Logger);
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public void AddSerilog_Should_Preserve_Static_Logger_When_Requested()
    {
        var previousLogger = Log.Logger;
        var staticSink = new CollectingSink();
        var newSink = new CollectingSink();
        var staticLogger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.Sink(staticSink)
            .CreateLogger();

        try
        {
            Log.Logger = staticLogger;
            var services = new ServiceCollection();
            services.AddSerilog(
                loggerConfiguration => loggerConfiguration
                    .MinimumLevel.Verbose()
                    .WriteTo.Sink(newSink),
                preserveStaticLogger: true
            );

            using var provider = services.BuildServiceProvider();
            var factory = provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>();
            factory.CreateLogger("Test").LogInformation("preserved");

            Assert.Same(staticLogger, Log.Logger);
            Assert.Empty(staticSink.Events);
            Assert.Single(newSink.Events);
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public void AddSerilog_Should_Write_To_Registered_Providers_When_Enabled()
    {
        var previousLogger = Log.Logger;
        var sink = new CollectingSink();
        var providerLogger = new RecordingLoggerProvider();

        try
        {
            var services = new ServiceCollection();
            services.AddSingleton<Microsoft.Extensions.Logging.ILoggerProvider>(providerLogger);
            services.AddSerilog(
                loggerConfiguration => loggerConfiguration
                    .MinimumLevel.Verbose()
                    .WriteTo.Sink(sink),
                writeToProviders: true
            );

            using var provider = services.BuildServiceProvider();
            var factory = provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>();
            factory.CreateLogger("Test").LogInformation("via provider");

            Assert.Single(sink.Events);
            Assert.Contains("via provider", providerLogger.Messages);
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public void AddSerilog_With_Logger_Instance_Should_Use_Provided_Logger()
    {
        var previousLogger = Log.Logger;
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration()
            .MinimumLevel.Verbose()
            .WriteTo.Sink(sink)
            .CreateLogger();

        try
        {
            var services = new ServiceCollection();
            services.AddSerilog(logger);

            using var provider = services.BuildServiceProvider();
            Assert.Same(logger, provider.GetRequiredService<ILogger>());

            var factory = provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>();
            factory.CreateLogger("Test").LogWarning("from provided logger");

            Assert.Single(sink.Events);
            Assert.Equal("from provided logger", sink.Events[0].RenderMessage());
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    [Fact]
    public void ReadFrom_Services_Should_Apply_DI_Serilog_Components()
    {
        var previousLogger = Log.Logger;
        var sink = new CollectingSink();
        var levelSwitch = new LoggingLevelSwitch(LogEventLevel.Warning);

        try
        {
            var services = new ServiceCollection();
            services.AddSingleton(levelSwitch);
            services.AddSingleton<ILogEventEnricher>(new TestEnricher());
            services.AddSingleton<ILogEventFilter>(new BlockedMessageFilter());
            services.AddSingleton<ILogEventSink>(sink);
            services.AddSerilog((serviceProvider, loggerConfiguration) =>
                loggerConfiguration.ReadFrom.Services(serviceProvider)
            );

            using var provider = services.BuildServiceProvider();
            var logger = provider.GetRequiredService<ILogger>();

            logger.Debug("debug hidden by level switch");
            logger.Warning("blocked by filter");
            logger.Warning("visible");

            var logEvent = Assert.Single(sink.Events);
            Assert.Equal("visible", logEvent.RenderMessage());
            Assert.Equal("yes", logEvent.Properties["FromServices"].ToString().Trim('"'));
        }
        finally
        {
            Log.Logger = previousLogger;
        }
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = new List<LogEvent>();

        public void Emit(LogEvent logEvent)
        {
            lock (Events)
            {
                Events.Add(logEvent);
            }
        }
    }

    private sealed class TestEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            logEvent.AddOrUpdateProperty(
                new LogEventProperty("FromServices", new ScalarValue("yes"))
            );
        }
    }

    private sealed class BlockedMessageFilter : ILogEventFilter
    {
        public bool IsEnabled(LogEvent logEvent)
        {
            return logEvent.RenderMessage() != "blocked by filter";
        }
    }

    private sealed class RecordingLoggerProvider : Microsoft.Extensions.Logging.ILoggerProvider
    {
        public List<string> Messages { get; } = new List<string>();

        public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName)
        {
            return new RecordingLogger(Messages);
        }

        public void Dispose()
        {
        }

        private sealed class RecordingLogger : Microsoft.Extensions.Logging.ILogger
        {
            private readonly List<string> _messages;

            public RecordingLogger(List<string> messages)
            {
                _messages = messages;
            }

            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                lock (_messages)
                {
                    _messages.Add(formatter(state, exception));
                }
            }
        }
    }
}
