using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Owin;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.VirtualFileSystem;
using Volo.Abp.VirtualFileSystem;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

internal sealed class TestVirtualFileProvider : IVirtualFileProvider
{
    private readonly Dictionary<string, TestVirtualFile> _files =
        new Dictionary<string, TestVirtualFile>(StringComparer.OrdinalIgnoreCase);

    public TestVirtualFileProvider AddFile(string path, string content)
    {
        var normalized = Normalize(path);
        _files[normalized] = new TestVirtualFile(normalized, content);
        return this;
    }

    public IFileInfo GetFileInfo(string subpath)
    {
        var normalized = Normalize(subpath);
        return _files.TryGetValue(normalized, out var file)
            ? file
            : new NotFoundFileInfo(subpath);
    }

    public IDirectoryContents GetDirectoryContents(string subpath)
    {
        var normalized = Normalize(subpath).TrimEnd('/');
        var matches = _files
            .Where(pair =>
                pair.Key.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                pair.Key.StartsWith(normalized + "/", StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair.Value)
            .ToList();
        return matches.Count > 0
            ? new TestDirectoryContents(matches)
            : NotFoundDirectoryContents.Singleton;
    }

    public IChangeToken Watch(string filter)
    {
        return NullChangeToken.Singleton;
    }

    private static string Normalize(string path)
    {
        return "/" + (path ?? string.Empty).Replace('\\', '/').TrimStart('/');
    }

    private sealed class TestDirectoryContents : IDirectoryContents
    {
        private readonly IReadOnlyList<IFileInfo> _files;

        public bool Exists => true;

        public TestDirectoryContents(IReadOnlyList<IFileInfo> files)
        {
            _files = files;
        }

        public IEnumerator<IFileInfo> GetEnumerator()
        {
            return _files.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    private sealed class TestVirtualFile : IFileInfo
    {
        private readonly byte[] _bytes;

        public bool Exists => true;

        public long Length => _bytes.Length;

        public string? PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified { get; } =
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public bool IsDirectory => false;

        public TestVirtualFile(string path, string content)
        {
            Name = path.Substring(path.LastIndexOf('/') + 1);
            _bytes = Encoding.UTF8.GetBytes(content);
        }

        public Stream CreateReadStream()
        {
            return new MemoryStream(_bytes, writable: false);
        }
    }
}

internal sealed class TestPhysicalVirtualPathProvider : VirtualPathProvider
{
    private readonly Dictionary<string, string> _files =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public TestPhysicalVirtualPathProvider AddFile(string virtualPath, string content)
    {
        _files[virtualPath] = content;
        return this;
    }

    public override bool FileExists(string virtualPath)
    {
        return _files.ContainsKey(virtualPath);
    }

    public override VirtualFile GetFile(string virtualPath)
    {
        if (_files.TryGetValue(virtualPath, out var content))
        {
            return new TestPhysicalVirtualFile(virtualPath, content);
        }

        throw new FileNotFoundException(virtualPath);
    }

    public override bool DirectoryExists(string virtualDir)
    {
        return _files.Keys.Any(path =>
            path.StartsWith(virtualDir.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase));
    }

    public override VirtualDirectory GetDirectory(string virtualDir)
    {
        return new TestPhysicalVirtualDirectory(virtualDir);
    }

    public override string GetFileHash(string virtualPath, IEnumerable virtualPathDependencies)
    {
        return _files.TryGetValue(virtualPath, out var content)
            ? "physical:" + content
            : base.GetFileHash(virtualPath, virtualPathDependencies);
    }

    public override CacheDependency? GetCacheDependency(
        string virtualPath,
        IEnumerable virtualPathDependencies,
        DateTime utcStart)
    {
        return null;
    }

    private sealed class TestPhysicalVirtualFile : VirtualFile
    {
        private readonly byte[] _bytes;

        public TestPhysicalVirtualFile(string virtualPath, string content)
            : base(virtualPath)
        {
            _bytes = Encoding.UTF8.GetBytes(content);
        }

        public override Stream Open()
        {
            return new MemoryStream(_bytes, writable: false);
        }
    }

    private sealed class TestPhysicalVirtualDirectory : VirtualDirectory
    {
        public TestPhysicalVirtualDirectory(string virtualPath)
            : base(virtualPath)
        {
        }

        public override IEnumerable Directories => Array.Empty<object>();

        public override IEnumerable Files => Array.Empty<object>();

        public override IEnumerable Children => Array.Empty<object>();
    }
}

public class VirtualFileSystemTests
{
    [Fact]
    public void VirtualPathProvider_Should_Resolve_Virtual_Views_And_Prefer_Physical_Files()
    {
        var virtualProvider = new TestVirtualFileProvider()
            .AddFile("/Views/Shared/Components/ModuleInfo/Default.cshtml", "virtual view")
            .AddFile("/Views/Shared/Override.cshtml", "virtual override")
            .AddFile("/Themes/Custom/Application.cshtml", "virtual theme")
            .AddFile("/Localization/en.json", "not a view")
            .AddFile("/VirtualFiles/readme.txt", "not a view")
            .AddFile("/Views/Shared/evil.txt", "not a view");
        var physicalProvider = new TestPhysicalVirtualPathProvider()
            .AddFile("~/Views/Home/Index.cshtml", "physical home")
            .AddFile("~/Views/Shared/Override.cshtml", "physical override");
        var provider = new AbpMvcVirtualPathProvider(
            physicalProvider,
            virtualProvider,
            new AbpMvcVirtualFileSystemOptions()
        );

        Assert.True(provider.FileExists("~/Views/Home/Index.cshtml"));
        Assert.Equal("physical home", ReadVirtualFile(provider.GetFile("~/Views/Home/Index.cshtml")));

        Assert.True(provider.FileExists("~/Views/Shared/Override.cshtml"));
        Assert.Equal(
            "physical override",
            ReadVirtualFile(provider.GetFile("~/Views/Shared/Override.cshtml"))
        );

        Assert.True(provider.FileExists("~/Views/Shared/Components/ModuleInfo/Default.cshtml"));
        Assert.Equal(
            "virtual view",
            ReadVirtualFile(provider.GetFile("~/Views/Shared/Components/ModuleInfo/Default.cshtml"))
        );
        Assert.True(provider.FileExists("~/Themes/Custom/Application.cshtml"));
        Assert.Equal(
            "virtual theme",
            ReadVirtualFile(provider.GetFile("~/Themes/Custom/Application.cshtml"))
        );

        Assert.False(provider.FileExists("~/Localization/en.json"));
        Assert.False(provider.FileExists("~/VirtualFiles/readme.txt"));
        Assert.False(provider.FileExists("~/Views/Shared/evil.txt"));
        Assert.False(provider.FileExists("~/Views/Shared/../../Localization/en.json"));

        Assert.True(provider.DirectoryExists("~/Views/Shared"));
        Assert.False(provider.DirectoryExists("~/Localization"));

        var virtualPath = "~/Views/Shared/Components/ModuleInfo/Default.cshtml";
        Assert.False(string.IsNullOrWhiteSpace(provider.GetFileHash(virtualPath, Array.Empty<string>())));
        Assert.Null(provider.GetCacheDependency(virtualPath, Array.Empty<string>(), DateTime.UtcNow));
        Assert.Equal(
            "physical:physical home",
            provider.GetFileHash("~/Views/Home/Index.cshtml", Array.Empty<string>())
        );
    }

    [Fact]
    public void VirtualPathProvider_Should_Respect_Disabled_Virtual_Views()
    {
        var virtualProvider = new TestVirtualFileProvider()
            .AddFile("/Views/Shared/Module.cshtml", "virtual view");
        var options = new AbpMvcVirtualFileSystemOptions
        {
            EnableVirtualViews = false
        };
        var provider = new AbpMvcVirtualPathProvider(
            new TestPhysicalVirtualPathProvider(),
            virtualProvider,
            options
        );

        Assert.False(provider.FileExists("~/Views/Shared/Module.cshtml"));
    }

    [Fact]
    public void WebRootFileProvider_Should_Compose_Physical_WebRoot_And_Virtual_WwwRoot_Files()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            WriteFile(rootPath, "css/physical.css", "physical css");
            WriteFile(rootPath, "css/override.css", "physical override");
            var virtualProvider = new TestVirtualFileProvider()
                .AddFile("/wwwroot/css/virtual.css", "virtual css")
                .AddFile("/wwwroot/css/override.css", "virtual override")
                .AddFile("/wwwroot/Themes/Module/module.css", "theme css")
                .AddFile("/Other/not-webroot.css", "not webroot");
            var provider = new AbpVirtualFileSystemWebRootFileProvider(virtualProvider, rootPath);

            Assert.Equal(rootPath, provider.RootPath);
            Assert.Equal(
                "physical css",
                ReadFileInfo(provider.GetFileInfo("~/css/physical.css"))
            );
            Assert.Equal(
                "physical override",
                ReadFileInfo(provider.GetFileInfo("css/override.css"))
            );
            Assert.Equal(
                "virtual css",
                ReadFileInfo(provider.GetFileInfo("~/css/virtual.css"))
            );
            Assert.Equal(
                "theme css",
                ReadFileInfo(provider.GetFileInfo("Themes/Module/module.css"))
            );
            Assert.False(provider.GetFileInfo("css/missing.css").Exists);
            Assert.False(provider.GetFileInfo("Other/not-webroot.css").Exists);
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    [Fact]
    public void WebRootFileProvider_Should_Resolve_Configured_WwwRoot_From_Application_Root()
    {
        var applicationRootPath = CreateTempDirectory();
        try
        {
            WriteFile(applicationRootPath, "wwwroot/css/app.css", "default web root");

            var defaultProvider = new AbpWebRootFileProvider(
                applicationRootPath,
                new AbpWebRootOptions()
            );
            Assert.Equal(
                Path.Combine(applicationRootPath, "wwwroot"),
                defaultProvider.RootPath
            );
            Assert.Equal(
                "default web root",
                ReadFileInfo(defaultProvider.GetFileInfo("~/css/app.css"))
            );

            WriteFile(applicationRootPath, "public/site.css", "custom web root");
            var customProvider = new AbpWebRootFileProvider(
                applicationRootPath,
                new AbpWebRootOptions { WebRootPath = "public" }
            );
            Assert.Equal(Path.Combine(applicationRootPath, "public"), customProvider.RootPath);
            Assert.Equal(
                "custom web root",
                ReadFileInfo(customProvider.GetFileInfo("site.css"))
            );
        }
        finally
        {
            DeleteDirectory(applicationRootPath);
        }
    }

    [Fact]
    public void WebRootFileProvider_Should_Resolve_View_Scripts_From_Application_Root()
    {
        var applicationRootPath = CreateTempDirectory();
        var webRootPath = Path.Combine(applicationRootPath, "wwwroot");
        try
        {
            Directory.CreateDirectory(webRootPath);
            WriteFile(applicationRootPath, "Views/Test/Index.cshtml.js", "view script");
            var provider = new AbpVirtualFileSystemWebRootFileProvider(
                new TestVirtualFileProvider(),
                new AbpWebRootFileProvider(webRootPath, applicationRootPath),
                new AbpMvcVirtualFileSystemOptions()
            );

            Assert.Equal(webRootPath, provider.RootPath);
            Assert.Equal(
                "view script",
                ReadFileInfo(provider.GetFileInfo("~/Views/Test/Index.cshtml.js"))
            );
        }
        finally
        {
            DeleteDirectory(applicationRootPath);
        }
    }

    [Fact]
    public void VirtualFileAssetResolver_Should_Serve_Allowed_Virtual_And_Physical_WebRoot_Assets()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            WriteFile(rootPath, "css/physical.css", "physical css");
            var virtualProvider = new TestVirtualFileProvider()
                .AddFile("/wwwroot/abp/modules/Sample/module-ui.css", "virtual css")
                .AddFile("/wwwroot/Themes/Custom/app.css", "theme css")
                .AddFile("/wwwroot/Other/secret.css", "secret")
                .AddFile("/wwwroot/abp/modules/Sample/blocked.exe", "blocked")
                .AddFile("/Localization/en.json", "localization")
                .AddFile("/Views/Shared/View.cshtml", "view");
            var resolver = new AbpVirtualFileAssetResolver(
                virtualProvider,
                new AbpWebRootFileProvider(rootPath),
                Microsoft.Extensions.Options.Options.Create(new AbpMvcVirtualFileSystemOptions())
            );

            Assert.True(resolver.TryGetAsset(
                "/abp/modules/Sample/module-ui.css",
                includePhysicalFiles: false,
                out var asset
            ));
            Assert.NotNull(asset);
            Assert.Equal("virtual css", Encoding.UTF8.GetString(asset!.Content));
            Assert.Equal("text/css; charset=utf-8", asset.ContentType);
            Assert.False(string.IsNullOrWhiteSpace(asset.ETag));

            Assert.True(resolver.TryGetAsset(
                "/abp/modules/Sample/module-ui.css?v=1",
                includePhysicalFiles: false,
                out _));
            Assert.True(resolver.TryGetAsset(
                "/Themes/Custom/app.css",
                includePhysicalFiles: false,
                out var themeAsset
            ));
            Assert.Equal("theme css", Encoding.UTF8.GetString(themeAsset!.Content));
            Assert.True(resolver.TryGetAsset(
                "/Other/secret.css",
                includePhysicalFiles: false,
                out var otherAsset
            ));
            Assert.Equal("secret", Encoding.UTF8.GetString(otherAsset!.Content));

            Assert.False(resolver.TryGetAsset(
                "/css/physical.css",
                includePhysicalFiles: false,
                out _
            ));
            Assert.True(resolver.TryGetAsset(
                "/css/physical.css",
                includePhysicalFiles: true,
                out var physicalAsset
            ));
            Assert.Equal("physical css", Encoding.UTF8.GetString(physicalAsset!.Content));

            Assert.False(resolver.TryGetAsset(
                "/abp/modules/Sample/blocked.exe",
                includePhysicalFiles: false,
                out _
            ));
            Assert.False(resolver.TryGetAsset(
                "/Localization/en.json",
                includePhysicalFiles: false,
                out _
            ));
            Assert.False(resolver.TryGetAsset(
                "/Views/Shared/View.cshtml",
                includePhysicalFiles: false,
                out _
            ));
            Assert.False(resolver.TryGetAsset(
                "/abp/../Localization/en.json",
                includePhysicalFiles: false,
                out _
            ));
            Assert.False(resolver.TryGetAsset(
                "/abp/modules/Sample/missing.css",
                includePhysicalFiles: false,
                out _
            ));
            Assert.False(resolver.TryGetAsset(
                "/wwwroot/abp/modules/Sample/module-ui.css",
                includePhysicalFiles: false,
                out _
            ));
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    [Fact]
    public void VirtualFileAssetResolver_Should_Respect_Disabled_Static_Files()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            var resolver = new AbpVirtualFileAssetResolver(
                new TestVirtualFileProvider().AddFile("/wwwroot/module.css", "css"),
                new AbpWebRootFileProvider(rootPath),
                Microsoft.Extensions.Options.Options.Create(new AbpMvcVirtualFileSystemOptions
                {
                    EnableVirtualStaticFiles = false
                })
            );

            Assert.False(resolver.TryGetAsset(
                "/module.css",
                includePhysicalFiles: false,
                out _
            ));
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    [Fact]
    public async Task VirtualFilesMiddleware_Should_Serve_Assets_And_Support_Conditional_Requests()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            WriteFile(rootPath, "css/physical.css", "physical css");
            var virtualProvider = new TestVirtualFileProvider()
                .AddFile("/wwwroot/abp/modules/Sample/module-ui.css", "virtual css");
            using var host = MvcTestOwinHost.Create(
                configureServices: services =>
                {
                    services.Replace(
                        ServiceDescriptor.Singleton<IVirtualFileProvider>(virtualProvider)
                    );
                    services.Replace(
                        ServiceDescriptor.Singleton<IAbpWebRootFileProvider>(
                            new AbpVirtualFileSystemWebRootFileProvider(virtualProvider, rootPath)
                        )
                    );
                },
                configurePipeline: app =>
                {
                    app.UseAbpVirtualFiles();
                    app.Run(context =>
                    {
                        context.Response.StatusCode = 418;
                        return Task.CompletedTask;
                    });
                }
            );

            var response = await InvokeRequest(host, "/abp/modules/Sample/module-ui.css");
            Assert.Equal(200, response.StatusCode);
            Assert.Equal("text/css; charset=utf-8", response.Headers["Content-Type"]);
            Assert.Equal("virtual css", response.Body);
            Assert.False(string.IsNullOrWhiteSpace(response.Headers["ETag"]));
            Assert.Contains("public,max-age=", response.Headers["Cache-Control"]);
            Assert.Equal("nosniff", response.Headers["X-Content-Type-Options"]);

            var physical = await InvokeRequest(host, "/css/physical.css");
            Assert.Equal(200, physical.StatusCode);
            Assert.Equal("physical css", physical.Body);

            var conditional = await InvokeRequest(
                host,
                "/abp/modules/Sample/module-ui.css",
                ifNoneMatch: response.Headers["ETag"]
            );
            Assert.Equal(304, conditional.StatusCode);
            Assert.Equal(string.Empty, conditional.Body);

            var head = await InvokeRequest(
                host,
                "/abp/modules/Sample/module-ui.css",
                method: "HEAD"
            );
            Assert.Equal(200, head.StatusCode);
            Assert.Equal(string.Empty, head.Body);
            Assert.Equal("11", head.Headers["Content-Length"]);

            var missing = await InvokeRequest(host, "/abp/modules/Sample/missing.css");
            Assert.Equal(418, missing.StatusCode);

            var disallowed = await InvokeRequest(host, "/abp/modules/Sample/file.exe");
            Assert.Equal(418, disallowed.StatusCode);

            var directWebRoot = await InvokeRequest(host, "/wwwroot/abp/modules/Sample/module-ui.css");
            Assert.Equal(418, directWebRoot.StatusCode);

            var post = await InvokeRequest(
                host,
                "/abp/modules/Sample/module-ui.css",
                method: "POST"
            );
            Assert.Equal(418, post.StatusCode);
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    [Fact]
    public async Task BundleManager_Should_Read_And_Bundle_Virtual_Assets()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            var virtualProvider = new TestVirtualFileProvider()
                .AddFile("/wwwroot/abp/modules/Sample/module.css", "body { color: red; }")
                .AddFile("/wwwroot/Themes/Sample/theme.css", "body { background: blue; }");
            using var host = MvcTestOwinHost.Create(configureServices: services =>
            {
                services.Replace(
                    ServiceDescriptor.Singleton<IVirtualFileProvider>(virtualProvider)
                );
                services.Replace(
                    ServiceDescriptor.Singleton<IAbpWebRootFileProvider>(
                        new AbpVirtualFileSystemWebRootFileProvider(virtualProvider, rootPath)
                    )
                );
                services.Configure<AbpBundlingOptions>(options =>
                {
                    options.Mode = BundlingMode.Bundle;
                    options.StyleBundles.Add("ModuleStyles", bundle => bundle.AddFiles(
                        "~/abp/modules/Sample/module.css",
                        "~/Themes/Sample/theme.css"
                    ));
                });
            });
            using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
            var manager = scope.ServiceProvider.GetRequiredService<IBundleManager>();
            var files = await manager.GetStyleBundleFilesAsync("ModuleStyles");

            Assert.Single(files);
            Assert.StartsWith("/__bundles/ModuleStyles.", files[0].FileName);
            Assert.EndsWith(".css", files[0].FileName);

            var store = host.Bootstrapper.ServiceProvider.GetRequiredService<IBundleStore>();
            Assert.True(store.TryGet(files[0].FileName, out var content));
            Assert.Contains("color: red", content);
            Assert.Contains("background: blue", content);
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    private static async Task<(int StatusCode, string Body, Microsoft.Owin.IHeaderDictionary Headers)> InvokeRequest(
        MvcTestOwinHost host,
        string path,
        string method = "GET",
        string? ifNoneMatch = null)
    {
        var body = new MemoryStream();
        var context = OwinTestHelper.CreateContext(
            method: method,
            path: path,
            configure: c =>
            {
                c.Response.Body = body;
                if (ifNoneMatch != null)
                {
                    c.Request.Headers.Set("If-None-Match", ifNoneMatch);
                }
            }
        );

        await host.InvokeAsync(context);

        body.Position = 0;
        var text = new StreamReader(body, Encoding.UTF8).ReadToEnd();
        return (context.Response.StatusCode, text, context.Response.Headers);
    }

    private static string ReadVirtualFile(VirtualFile file)
    {
        using var stream = file.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static string ReadFileInfo(IFileInfo fileInfo)
    {
        Assert.True(fileInfo.Exists, "Expected file to exist: " + fileInfo.Name);
        using var stream = fileInfo.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "AbpVirtualFileSystemTests",
            Guid.NewGuid().ToString("N")
        );
        Directory.CreateDirectory(path);
        return path;
    }

    private static void WriteFile(string rootPath, string relativePath, string content)
    {
        var path = Path.Combine(
            rootPath,
            relativePath.Replace('/', Path.DirectorySeparatorChar)
        );
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory!);
        }

        File.WriteAllText(path, content, new UTF8Encoding(false));
    }

    private static void DeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup.
        }
    }
}
