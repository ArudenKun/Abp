using System;
using System.Collections.Generic;
using Hangfire.Logging;
using Microsoft.Extensions.Logging;
using Volo.Abp.AspNet.Hangfire;
using Xunit;
using HangfireLogLevel = Hangfire.Logging.LogLevel;
using MsLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Volo.Abp.AspNet.HangFire.Tests;

public class AbpHangfireLogProviderTests
{
    [Fact]
    public void GetLogger_Should_Create_Logger_With_Category_Name()
    {
        var factory = new RecordingLoggerFactory();
        var provider = new AbpHangfireLogProvider(factory);

        var logger = provider.GetLogger("Hangfire.Test");

        Assert.NotNull(logger);
        Assert.Equal("Hangfire.Test", factory.LastCategoryName);
    }

    [Fact]
    public void Log_Should_Return_False_When_Logger_Is_Disabled()
    {
        var factory = new RecordingLoggerFactory { Enabled = false };
        var log = new AbpHangfireLogProvider(factory).GetLogger("Hangfire.Test");
        var invoked = false;

        var result = log.Log(HangfireLogLevel.Debug, () => { invoked = true; return "message"; });

        Assert.False(result);
        Assert.False(invoked);
        Assert.Empty(factory.Logger.Entries);
    }

    [Fact]
    public void Log_Should_Return_True_When_Message_Factory_Is_Null()
    {
        var factory = new RecordingLoggerFactory();
        var log = new AbpHangfireLogProvider(factory).GetLogger("Hangfire.Test");

        Assert.True(log.Log(HangfireLogLevel.Debug, null));
        Assert.Empty(factory.Logger.Entries);
    }

    [Theory]
    [InlineData(HangfireLogLevel.Trace, MsLogLevel.Trace)]
    [InlineData(HangfireLogLevel.Debug, MsLogLevel.Debug)]
    [InlineData(HangfireLogLevel.Info, MsLogLevel.Information)]
    [InlineData(HangfireLogLevel.Warn, MsLogLevel.Warning)]
    [InlineData(HangfireLogLevel.Error, MsLogLevel.Error)]
    [InlineData(HangfireLogLevel.Fatal, MsLogLevel.Critical)]
    public void Log_Should_Map_Levels_And_Forward_Message_And_Exception(
        HangfireLogLevel hangfireLevel,
        MsLogLevel expectedLevel
    )
    {
        var factory = new RecordingLoggerFactory();
        var log = new AbpHangfireLogProvider(factory).GetLogger("Hangfire.Test");
        var exception = new InvalidOperationException("boom");

        var result = log.Log(hangfireLevel, () => "message", exception);

        Assert.True(result);
        var entry = Assert.Single(factory.Logger.Entries);
        Assert.Equal(expectedLevel, entry.Level);
        Assert.Equal("message", entry.Message);
        Assert.Same(exception, entry.Exception);
    }

    private sealed class RecordingLoggerFactory : ILoggerFactory
    {
        public bool Enabled { get; set; } = true;

        public string? LastCategoryName { get; private set; }

        public RecordingLogger Logger { get; } = new RecordingLogger();

        public ILogger CreateLogger(string categoryName)
        {
            LastCategoryName = categoryName;
            Logger.Enabled = Enabled;
            return Logger;
        }

        public void AddProvider(ILoggerProvider provider)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class RecordingLogger : ILogger
    {
        public bool Enabled { get; set; } = true;

        public List<(MsLogLevel Level, string? Message, Exception? Exception)> Entries { get; } = new();

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull
        {
            return NullDisposable.Instance;
        }

        public bool IsEnabled(MsLogLevel logLevel) => Enabled;

        public void Log<TState>(
            MsLogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            Entries.Add((logLevel, formatter(state, exception), exception));
        }
    }

    private sealed class NullDisposable : IDisposable
    {
        public static NullDisposable Instance { get; } = new NullDisposable();

        public void Dispose()
        {
        }
    }
}
