using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.Minify;
using Volo.Abp.Minify.Scripts;
using Volo.Abp.Minify.Styles;

namespace Volo.Abp.AspNet.Mvc.Tests;

internal sealed class BundlingTestEnvironment : IDisposable
{
    public string RootPath { get; }

    public MvcTestOwinHost Host { get; }

    public IServiceProvider Services => Host.Bootstrapper.ServiceProvider;

    public IBundleStore Store => Services.GetRequiredService<IBundleStore>();

    public BundlingTestEnvironment(
        Action<AbpBundlingOptions>? configureOptions = null,
        IDictionary<string, string>? files = null,
        Action<IServiceCollection>? configureServices = null,
        IAbpWebRootFileProvider? fileProvider = null)
    {
        RootPath = Path.Combine(
            Path.GetTempPath(),
            "AbpBundlingTests",
            Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(RootPath);

        if (files != null)
        {
            foreach (var file in files)
            {
                var path = Path.Combine(
                    RootPath,
                    file.Key.Replace('/', Path.DirectorySeparatorChar)
                );
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                File.WriteAllText(path, file.Value, new UTF8Encoding(false));
            }
        }

        var provider = fileProvider ?? new AbpWebRootFileProvider(RootPath);
        Host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.AddSingleton<IAbpWebRootFileProvider>(provider);
            if (configureOptions != null)
            {
                services.Configure(configureOptions);
            }

            configureServices?.Invoke(services);
        });
    }

    public IBundleManager CreateManager(IServiceProvider? services = null)
    {
        return (services ?? Services).GetRequiredService<IBundleManager>();
    }

    public IServiceScope CreateScope()
    {
        return Services.CreateScope();
    }

    public void Dispose()
    {
        Host.Dispose();
        try
        {
            if (Directory.Exists(RootPath))
            {
                Directory.Delete(RootPath, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup of temporary files.
        }
    }
}

internal sealed class TestWebRootFileProvider : IAbpWebRootFileProvider
{
    private readonly object _sync = new object();
    private readonly Dictionary<string, TestFileEntry> _files =
        new Dictionary<string, TestFileEntry>(StringComparer.OrdinalIgnoreCase);

    public string RootPath => "C:\\AbpBundlingTestRoot";

    public int GetFileInfoCallCount { get; private set; }

    public TestWebRootFileProvider(IDictionary<string, string> files)
    {
        foreach (var file in files)
        {
            _files[Normalize(file.Key)] = new TestFileEntry(file.Value);
        }
    }

    public IFileInfo GetFileInfo(string subpath)
    {
        GetFileInfoCallCount++;
        var normalized = Normalize(subpath);
        lock (_sync)
        {
            if (_files.TryGetValue(normalized, out var entry))
            {
                return new TestFileInfo(normalized, entry.Content);
            }
        }

        return new NotFoundFileInfo(normalized);
    }

    public IDirectoryContents GetDirectoryContents(string subpath)
    {
        return NotFoundDirectoryContents.Singleton;
    }

    public IChangeToken Watch(string filter)
    {
        var normalized = Normalize(filter);
        lock (_sync)
        {
            if (!_files.TryGetValue(normalized, out var entry))
            {
                entry = new TestFileEntry(string.Empty);
                _files[normalized] = entry;
            }

            return new CancellationChangeToken(entry.TokenSource.Token);
        }
    }

    public void Change(string path, string newContent)
    {
        var normalized = Normalize(path);
        TestFileEntry entry;
        lock (_sync)
        {
            if (!_files.TryGetValue(normalized, out entry!))
            {
                entry = new TestFileEntry(string.Empty);
                _files[normalized] = entry;
            }

            entry.Content = newContent;
        }

        entry.TokenSource.Cancel();
        lock (_sync)
        {
            entry.TokenSource = new CancellationTokenSource();
        }
    }

    private static string Normalize(string path)
    {
        return AbpWebRootFileProvider.NormalizePath(path);
    }

    private sealed class TestFileEntry
    {
        public string Content { get; set; }

        public CancellationTokenSource TokenSource { get; set; } =
            new CancellationTokenSource();

        public TestFileEntry(string content)
        {
            Content = content;
        }
    }

    private sealed class TestFileInfo : IFileInfo
    {
        private readonly byte[] _bytes;

        public bool Exists => true;

        public long Length => _bytes.Length;

        public string? PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified { get; } = DateTimeOffset.UtcNow;

        public bool IsDirectory => false;

        public TestFileInfo(string name, string content)
        {
            Name = name;
            _bytes = Encoding.UTF8.GetBytes(content);
        }

        public Stream CreateReadStream()
        {
            return new MemoryStream(_bytes, writable: false);
        }
    }
}

internal sealed class ThrowingJavascriptMinifier : IJavascriptMinifier
{
    public string Minify(
        string source,
        string? fileName = null,
        string? originalFileName = null)
    {
        throw new InvalidOperationException("Simulated minification failure.");
    }
}

internal sealed class ThrowingCssMinifier : ICssMinifier
{
    public string Minify(
        string source,
        string? fileName = null,
        string? originalFileName = null)
    {
        throw new InvalidOperationException("Simulated minification failure.");
    }
}
