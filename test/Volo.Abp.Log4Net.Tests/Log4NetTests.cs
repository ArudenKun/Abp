using System;
using System.IO;
using System.Linq;
using log4net.Appender;
using log4net.Config;
using log4net.Repository;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.Modularity;
using Xunit;

namespace Volo.Abp.Log4Net.Tests;

[DependsOn(typeof(AbpLog4NetModule))]
public class Log4NetDependencyTestModule : AbpModule
{
    public static string RepositoryName { get; set; } = string.Empty;
    public static string ConfigFile { get; set; } = string.Empty;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLog4NetOptions>(options =>
        {
            options.RepositoryName = RepositoryName;
            options.ConfigFile = ConfigFile;
        });
    }
}

public class Log4NetTests
{
    private sealed class TempLog4NetConfig : IDisposable
    {
        public string Path { get; }

        public TempLog4NetConfig(string rootLevel = "ALL")
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "abp-log4net-" + Guid.NewGuid().ToString("N") + ".config"
            );

            var xml =
                "<?xml version=\"1.0\" encoding=\"utf-8\" ?>" +
                "<log4net>" +
                "  <appender name=\"MemoryAppender\" type=\"log4net.Appender.MemoryAppender\">" +
                "    <layout type=\"log4net.Layout.PatternLayout\">" +
                "      <conversionPattern value=\"%level|%logger|%message|%exception\" />" +
                "    </layout>" +
                "  </appender>" +
                "  <root>" +
                $"    <level value=\"{rootLevel}\" />" +
                "    <appender-ref ref=\"MemoryAppender\" />" +
                "  </root>" +
                "</log4net>";

            File.WriteAllText(Path, xml);
        }

        public void Dispose()
        {
            try
            {
                if (File.Exists(Path))
                {
                    File.Delete(Path);
                }
            }
            catch
            {
                // Best effort cleanup of temp file.
            }
        }
    }

    private static MemoryAppender GetMemoryAppender(ILoggerRepository repository)
    {
        return repository.GetAppenders().OfType<MemoryAppender>().Single();
    }

    [Fact]
    public void Provider_Should_Write_All_Levels_With_Category_Message_And_Exception()
    {
        using var config = new TempLog4NetConfig();
        var repositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N");

        using var provider = new Log4NetLoggerProvider(new AbpLog4NetOptions
        {
            RepositoryName = repositoryName,
            ConfigFile = config.Path,
            ReloadOnChange = false
        });

        var logger = provider.CreateLogger("Sample.Category");

        Assert.True(logger.IsEnabled(LogLevel.Trace));
        Assert.True(logger.IsEnabled(LogLevel.Critical));

        logger.LogTrace("trace message");
        logger.LogDebug("debug message");
        logger.LogInformation("info message");
        logger.LogWarning("warn message");
        logger.LogError(new InvalidOperationException("boom"), "error message");
        logger.LogCritical("critical message");

        var appender = GetMemoryAppender(provider.Repository);
        var events = appender.GetEvents();

        Assert.Equal(6, events.Length);
        Assert.Equal(new[] { "TRACE", "DEBUG", "INFO", "WARN", "ERROR", "FATAL" },
            events.Select(e => e.Level!.Name).ToArray());

        Assert.All(events, e => Assert.Equal("Sample.Category", e.LoggerName));
        Assert.Equal("trace message", events[0].RenderedMessage);
        Assert.Equal("debug message", events[1].RenderedMessage);
        Assert.Equal("info message", events[2].RenderedMessage);
        Assert.Equal("warn message", events[3].RenderedMessage);
        Assert.Equal("error message", events[4].RenderedMessage);
        Assert.Equal("critical message", events[5].RenderedMessage);

        Assert.IsType<InvalidOperationException>(events[4].ExceptionObject);
        Assert.Equal("boom", events[4].ExceptionObject!.Message);
    }

    [Fact]
    public void IsEnabled_Should_Respect_Configured_Level()
    {
        using var config = new TempLog4NetConfig(rootLevel: "WARN");
        var repositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N");

        using var provider = new Log4NetLoggerProvider(new AbpLog4NetOptions
        {
            RepositoryName = repositoryName,
            ConfigFile = config.Path
        });

        var logger = provider.CreateLogger("Sample.Levels");

        Assert.False(logger.IsEnabled(LogLevel.Trace));
        Assert.False(logger.IsEnabled(LogLevel.Debug));
        Assert.False(logger.IsEnabled(LogLevel.Information));
        Assert.True(logger.IsEnabled(LogLevel.Warning));
        Assert.True(logger.IsEnabled(LogLevel.Error));
        Assert.True(logger.IsEnabled(LogLevel.Critical));

        logger.LogInformation("ignored");
        logger.LogWarning("written");

        var events = GetMemoryAppender(provider.Repository).GetEvents();
        Assert.Single(events);
        Assert.Equal("written", events[0].RenderedMessage);
    }

    [Fact]
    public void BeginScope_Should_Be_Safe_And_Disposable()
    {
        using var config = new TempLog4NetConfig();
        using var provider = new Log4NetLoggerProvider(new AbpLog4NetOptions
        {
            RepositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N"),
            ConfigFile = config.Path
        });

        var logger = provider.CreateLogger("Sample.Scope");

        using (var scope = logger.BeginScope("test scope"))
        {
            Assert.NotNull(scope);
        }

        logger.LogInformation("after scope");
        Assert.Single(GetMemoryAppender(provider.Repository).GetEvents());
    }

    [Fact]
    public void Missing_Config_File_Should_Fall_Back_Without_Throwing()
    {
        var missingFile = Path.Combine(
            Path.GetTempPath(),
            "abp-log4net-missing-" + Guid.NewGuid().ToString("N") + ".config"
        );

        using var provider = new Log4NetLoggerProvider(new AbpLog4NetOptions
        {
            RepositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N"),
            ConfigFile = missingFile,
            ConfigureFromAppConfig = false
        });

        var logger = provider.CreateLogger("Sample.Missing");
        var exception = Record.Exception(() => logger.LogInformation("no-op"));
        Assert.Null(exception);
    }

    [Fact]
    public void Missing_Config_File_Should_Throw_When_Requested()
    {
        var missingFile = Path.Combine(
            Path.GetTempPath(),
            "abp-log4net-missing-" + Guid.NewGuid().ToString("N") + ".config"
        );

        Assert.Throws<FileNotFoundException>(() =>
            new Log4NetLoggerProvider(new AbpLog4NetOptions
            {
                RepositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N"),
                ConfigFile = missingFile,
                ThrowIfConfigFileNotFound = true
            })
        );
    }

    [Fact]
    public void Module_Should_Register_Logging_Services_And_Provider()
    {
        using var config = new TempLog4NetConfig();
        Log4NetDependencyTestModule.RepositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N");
        Log4NetDependencyTestModule.ConfigFile = config.Path;

        using var app = AbpApplicationFactory.Create<Log4NetDependencyTestModule>();
        app.Initialize();

        var services = app.ServiceProvider;
        var providers = services.GetServices<ILoggerProvider>().OfType<Log4NetLoggerProvider>().ToList();
        Assert.Single(providers);

        var options = services.GetRequiredService<IOptions<AbpLog4NetOptions>>().Value;
        Assert.Equal(Log4NetDependencyTestModule.RepositoryName, options.RepositoryName);

        var loggerFactory = services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Module.Category");
        logger.LogError("module error");

        var events = GetMemoryAppender(providers[0].Repository).GetEvents();
        Assert.Contains(events, e => e.RenderedMessage == "module error" && e.LoggerName == "Module.Category");
    }

    [Fact]
    public void Module_Should_Be_Registered_As_Dependency()
    {
        using var config = new TempLog4NetConfig();
        Log4NetDependencyTestModule.RepositoryName = "AbpLog4NetTests-" + Guid.NewGuid().ToString("N");
        Log4NetDependencyTestModule.ConfigFile = config.Path;

        using var app = AbpApplicationFactory.Create<Log4NetDependencyTestModule>(options =>
        {
            options.Services.AddSingleton<ILoggerProvider>(new NoOpLoggerProvider());
        });
        app.Initialize();

        Assert.Contains(app.Modules, m => m.Type == typeof(AbpLog4NetModule));
    }

    private sealed class NoOpLoggerProvider : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => NullLogger.Instance;
        public void Dispose() { }
    }
}
