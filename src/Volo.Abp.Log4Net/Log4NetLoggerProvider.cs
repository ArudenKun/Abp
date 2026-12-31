using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Xml;
using log4net;
using log4net.Config;
using log4net.Repository;
using log4net.Repository.Hierarchy;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Volo.Abp.Log4Net;

/// <summary>
/// Configures a log4net repository and creates <see cref="Log4NetLogger"/> instances.
/// </summary>
public class Log4NetLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentDictionary<string, Log4NetLogger> _loggers =
        new ConcurrentDictionary<string, Log4NetLogger>(StringComparer.Ordinal);

    public ILoggerRepository Repository { get; }

    public AbpLog4NetOptions Options { get; }

    public Log4NetLoggerProvider(IOptions<AbpLog4NetOptions> options)
        : this(options.Value) { }

    public Log4NetLoggerProvider(AbpLog4NetOptions options)
    {
        Options = Check.NotNull(options, nameof(options));

        Repository = GetOrCreateRepository(options.RepositoryName);
        ConfigureRepository(Repository, options);
    }

    public ILogger CreateLogger(string categoryName)
    {
        Check.NotNullOrWhiteSpace(categoryName, nameof(categoryName));

        return _loggers.GetOrAdd(categoryName, name => new Log4NetLogger(
            Repository,
            Options.RepositoryName,
            name
        ));
    }

    public void Dispose()
    {
        _loggers.Clear();
    }

    protected virtual ILoggerRepository GetOrCreateRepository(string? repositoryName)
    {
        repositoryName = string.IsNullOrWhiteSpace(repositoryName) ? "AbpLog4Net" : repositoryName!;

        var existing = LogManager
            .GetAllRepositories()
            .FirstOrDefault(repository => repository.Name == repositoryName);

        if (existing != null)
        {
            return existing;
        }

        return LogManager.CreateRepository(repositoryName, typeof(Hierarchy));
    }

    protected virtual void ConfigureRepository(
        ILoggerRepository repository,
        AbpLog4NetOptions options
    )
    {
        var configPath = ResolveConfigFilePath(options.ConfigFile);

        if (configPath != null && File.Exists(configPath))
        {
            var fileInfo = new FileInfo(configPath);
            if (options.ReloadOnChange)
            {
                XmlConfigurator.ConfigureAndWatch(repository, fileInfo);
            }
            else
            {
                XmlConfigurator.Configure(repository, fileInfo);
            }

            return;
        }

        if (options.ThrowIfConfigFileNotFound)
        {
            throw new FileNotFoundException(
                $"The log4net configuration file could not be found: {options.ConfigFile}",
                options.ConfigFile
            );
        }

        if (options.ConfigureFromAppConfig)
        {
            try
            {
                XmlConfigurator.Configure(repository);
            }
            catch
            {
                // No log4net section in App.config/Web.config; the provider still works
                // with the repository's default (no-op) configuration.
            }
        }
    }

    protected virtual string? ResolveConfigFilePath(string? configFile)
    {
        if (string.IsNullOrWhiteSpace(configFile))
        {
            return null;
        }

        if (Path.IsPathRooted(configFile!))
        {
            return configFile;
        }

        var candidates = new[]
        {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFile!),
            Path.Combine(
                AppDomain.CurrentDomain.SetupInformation.ApplicationBase ?? string.Empty,
                configFile!
            ),
            Path.Combine(Environment.CurrentDirectory, configFile!),
        };

        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && File.Exists(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, configFile!);
    }
}
