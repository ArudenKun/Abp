using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Owin;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Volo.Abp.AspNet.Mvc.VirtualFileSystem;
using Volo.Abp.VirtualFileSystem;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class BundlingParityTests
{
    public sealed class DynamicScriptStyleContributor : BundleContributor
    {
        public override void ConfigureBundle(BundleConfigurationContext context)
        {
            context.Files.Add(new BundleFile("~/Content/dynamic.js"));
        }
    }

    [Fact]
    public void PreloadStyles_Should_Emit_Preload_Links_For_All_Or_Configured_Styles()
    {
        using var preloadAllEnvironment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.PreloadStylesByDefault = true;
                options.StyleBundles.Add("AllStyles", bundle => bundle.AddFiles(
                    "~/Content/app.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/app.css"] = "body { color: red; }"
            }
        );
        using var allScope = preloadAllEnvironment.CreateScope();
        var allHtml = CreateHtmlHelper(CreateRequestContext(allScope.ServiceProvider));
        var allStyles = allHtml.AbpStyleBundle("AllStyles").ToHtmlString();
        Assert.Contains("rel=\"preload\"", allStyles);
        Assert.Contains("as=\"style\"", allStyles);
        Assert.Contains("onload=\"this.rel='stylesheet'\"", allStyles);
        Assert.Contains("href=\"/Content/app.css\"", allStyles);

        using var selectiveEnvironment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.PreloadStyles.Add("~/Content/preloaded");
                options.StyleBundles.Add("MixedStyles", bundle => bundle.AddFiles(
                    "~/Content/preloaded.css",
                    "~/Content/normal.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/preloaded.css"] = ".preload {}",
                ["Content/normal.css"] = ".normal {}"
            }
        );
        using var selectiveScope = selectiveEnvironment.CreateScope();
        var selectiveHtml = CreateHtmlHelper(CreateRequestContext(selectiveScope.ServiceProvider));
        var mixedStyles = selectiveHtml.AbpStyleBundle("MixedStyles").ToHtmlString();
        Assert.Contains("rel=\"preload\"", mixedStyles);
        Assert.Contains("href=\"/Content/preloaded.css\"", mixedStyles);
        Assert.Contains("rel=\"stylesheet\"", mixedStyles);
        Assert.Contains("href=\"/Content/normal.css\"", mixedStyles);
    }

    [Fact]
    public void DeferScripts_Should_Support_Prefixes_And_File_Paths()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.DeferScripts.Add("~/Content/deferred");
                options.ScriptBundles.Add("Deferred", bundle => bundle.AddFiles(
                    "~/Content/deferred.js"
                ));
                options.ScriptBundles.Add("Normal", bundle => bundle.AddFiles(
                    "~/Content/normal.js"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/deferred.js"] = "var deferred = true;",
                ["Content/normal.js"] = "var normal = true;"
            }
        );
        using var scope = environment.CreateScope();
        var html = CreateHtmlHelper(CreateRequestContext(scope.ServiceProvider));

        var deferred = html.AbpScriptBundle("Deferred").ToHtmlString();
        var normal = html.AbpScriptBundle("Normal").ToHtmlString();

        Assert.Contains("defer=\"defer\"", deferred);
        Assert.DoesNotContain("defer", normal);
    }

    [Fact]
    public void Missing_Or_Empty_Files_Should_Not_Emit_Broken_Resource_Tags()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Scripts", bundle => bundle.AddFiles(
                    "~/Content/missing.js",
                    "~/Content/existing.js",
                    "~/Content/empty.js"
                ));
                options.StyleBundles.Add("Styles", bundle => bundle.AddFiles(
                    "~/Content/missing.css",
                    "~/Content/existing.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/existing.js"] = "var existing = true;",
                ["Content/empty.js"] = string.Empty,
                ["Content/existing.css"] = ".existing {}"
            }
        );
        using var scope = environment.CreateScope();
        var html = CreateHtmlHelper(CreateRequestContext(scope.ServiceProvider));

        var scripts = html.AbpScriptBundle("Scripts").ToHtmlString();
        Assert.Contains("Could not find the bundle file", scripts);
        Assert.Contains("missing.js", scripts);
        Assert.DoesNotContain("src=\"/Content/missing.js\"", scripts);
        Assert.DoesNotContain("empty.js", scripts);
        Assert.Contains("src=\"/Content/existing.js\"", scripts);

        var styles = html.AbpStyleBundle("Styles").ToHtmlString();
        Assert.Contains("Could not find the bundle file", styles);
        Assert.Contains("missing.css", styles);
        Assert.DoesNotContain("href=\"/Content/missing.css\"", styles);
        Assert.Contains("href=\"/Content/existing.css\"", styles);
    }

    [Fact]
    public void Dynamic_Bundle_Helpers_Should_Group_Files_And_Contributor_Types()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add(
                    "DynamicContributor",
                    bundle => bundle.AddContributors(typeof(DynamicScriptStyleContributor))
                );
            },
            files: new Dictionary<string, string>
            {
                ["Content/a.css"] = ".a {}",
                ["Content/b.css"] = ".b {}",
                ["Content/dynamic.js"] = "var dynamicValue = 1;"
            }
        );
        using var scope = environment.CreateScope();
        var html = CreateHtmlHelper(CreateRequestContext(scope.ServiceProvider));

        var styles = html.AbpStyleBundle(new[]
        {
            new BundleFile("~/Content/a.css"),
            new BundleFile("~/Content/b.css")
        }).ToHtmlString();
        var firstHref = ExtractAttribute(styles, "href");
        Assert.StartsWith("/__bundles/style-dynamic-", firstHref);
        Assert.EndsWith(".css", firstHref);
        Assert.True(environment.Store.TryGet(firstHref, out var styleContent));
        Assert.Contains(".a", styleContent);
        Assert.Contains(".b", styleContent);

        var stylesAgain = html.AbpStyleBundle(new[]
        {
            "~/Content/a.css",
            "~/Content/b.css"
        }).ToHtmlString();
        Assert.Equal(firstHref, ExtractAttribute(stylesAgain, "href"));

        var contributorScripts = html.AbpScriptBundle(new[]
        {
            typeof(DynamicScriptStyleContributor)
        }).ToHtmlString();
        var scriptSrc = ExtractAttribute(contributorScripts, "src");
        Assert.StartsWith("/__bundles/script-dynamic-", scriptSrc);
        Assert.EndsWith(".js", scriptSrc);
        Assert.True(environment.Store.TryGet(scriptSrc, out var scriptContent));
        Assert.Contains("var dynamicValue = 1;", scriptContent);
    }

    [Fact]
    public async System.Threading.Tasks.Task GlobalAssets_Should_Generate_Dynamic_Files_When_Bundling_Is_Enabled()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            WriteFile(rootPath, "Content/style.css", "body { color: green; }");
            WriteFile(rootPath, "Content/script.js", "var globalValue = 1");

            using var host = MvcTestOwinHost.Create(
                configureServices: services =>
                {
                    services.Replace(
                        ServiceDescriptor.Singleton<IAbpWebRootFileProvider>(
                            new AbpVirtualFileSystemWebRootFileProvider(
                                new TestVirtualFileProvider(),
                                rootPath
                            )
                        )
                    );
                    services.Configure<AbpBundlingOptions>(options =>
                    {
                        options.Mode = BundlingMode.Bundle;
                        options.StyleBundles.Add("GlobalAssetStyles", bundle => bundle.AddFiles(
                            "~/Content/style.css"
                        ));
                        options.ScriptBundles.Add("GlobalAssetScripts", bundle => bundle.AddFiles(
                            "~/Content/script.js"
                        ));
                        options.GlobalAssets.Enabled = true;
                        options.GlobalAssets.GlobalStyleBundleName = "GlobalAssetStyles";
                        options.GlobalAssets.GlobalScriptBundleName = "GlobalAssetScripts";
                        options.GlobalAssets.CssFileName = "generated.css";
                        options.GlobalAssets.JavaScriptFileName = "generated.js";
                    });
                },
                configurePipeline: app =>
                {
                    app.UseAbpVirtualFiles();
                    app.Run(context =>
                    {
                        context.Response.StatusCode = 404;
                        return System.Threading.Tasks.Task.CompletedTask;
                    });
                }
            );

            var dynamicFileProvider = host.Bootstrapper.ServiceProvider
                .GetRequiredService<IDynamicFileProvider>();
            var cssInfo = dynamicFileProvider.GetFileInfo("/wwwroot/generated.css");
            Assert.True(cssInfo.Exists);
            Assert.Contains("color: green", ReadFileInfo(cssInfo));

            var jsInfo = dynamicFileProvider.GetFileInfo("/wwwroot/generated.js");
            Assert.True(jsInfo.Exists);
            Assert.Contains("var globalValue = 1", ReadFileInfo(jsInfo));

            var resolver = host.Bootstrapper.ServiceProvider
                .GetRequiredService<AbpVirtualFileAssetResolver>();
            Assert.True(resolver.TryGetAsset("/generated.css", includePhysicalFiles: false, out var asset));
            Assert.Contains("color: green", Encoding.UTF8.GetString(asset!.Content));
            Assert.True(resolver.TryGetAsset("/generated.js", includePhysicalFiles: false, out var scriptAsset));
            Assert.Contains("var globalValue = 1", Encoding.UTF8.GetString(scriptAsset!.Content));

            var body = new MemoryStream();
            var context = OwinTestHelper.CreateContext(
                path: "/generated.css",
                configure: c => c.Response.Body = body
            );
            await host.InvokeAsync(context);
            body.Position = 0;
            Assert.Equal(200, context.Response.StatusCode);
            Assert.Contains("color: green", new StreamReader(body, Encoding.UTF8).ReadToEnd());
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    [Fact]
    public void GlobalAssets_Should_Adjust_Css_Paths_And_Append_Semicolons_Without_Bundling()
    {
        var rootPath = CreateTempDirectory();
        try
        {
            WriteFile(
                rootPath,
                "Content/css/style.css",
                "body { background: url(../images/bg.png); }"
            );
            WriteFile(rootPath, "Content/js/script.js", "var unbundled = true");

            using var host = MvcTestOwinHost.Create(configureServices: services =>
            {
                services.Replace(
                    ServiceDescriptor.Singleton<IAbpWebRootFileProvider>(
                        new AbpVirtualFileSystemWebRootFileProvider(
                            new TestVirtualFileProvider(),
                            rootPath
                        )
                    )
                );
                services.Configure<AbpBundlingOptions>(options =>
                {
                    options.Mode = BundlingMode.None;
                    options.StyleBundles.Add("GlobalStyles", bundle => bundle.AddFiles(
                        "~/Content/css/style.css"
                    ));
                    options.ScriptBundles.Add("GlobalScripts", bundle => bundle.AddFiles(
                        "~/Content/js/script.js"
                    ));
                    options.GlobalAssets.Enabled = true;
                    options.GlobalAssets.GlobalStyleBundleName = "GlobalStyles";
                    options.GlobalAssets.GlobalScriptBundleName = "GlobalScripts";
                });
            });

            var dynamicFileProvider = host.Bootstrapper.ServiceProvider
                .GetRequiredService<IDynamicFileProvider>();

            var css = ReadFileInfo(dynamicFileProvider.GetFileInfo("/wwwroot/global.css"));
            Assert.Contains("/*~/Content/css/style.css*/", css);
            Assert.Contains("Content/images/bg.png", css);

            var js = ReadFileInfo(dynamicFileProvider.GetFileInfo("/wwwroot/global.js"));
            Assert.Contains("var unbundled = true;", js);
        }
        finally
        {
            DeleteDirectory(rootPath);
        }
    }

    private static string ExtractAttribute(string html, string attributeName)
    {
        var match = System.Text.RegularExpressions.Regex.Match(
            html,
            "\\s" + attributeName + "=\"(?<value>[^\"]+)\""
        );
        Assert.True(match.Success, html);
        return match.Groups["value"].Value;
    }

    private static RequestContext CreateRequestContext(IServiceProvider services)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/Views/Test"));
        request.SetupGet(r => r.Path).Returns("/Views/Test");
        request.SetupGet(r => r.RawUrl).Returns("/Views/Test");

        var response = new Mock<HttpResponseBase>();
        response
            .Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
            .Returns((string path) => path);

        var items = new Dictionary<string, object>
        {
            [AbpAspNetConsts.OwinEnvironmentKey] = new Dictionary<string, object>
            {
                [AbpAspNetConsts.RequestServicesKey] = services
            }
        };

        var httpContext = new Mock<HttpContextBase>();
        httpContext.SetupGet(c => c.Items).Returns(items);
        httpContext.SetupGet(c => c.Request).Returns(request.Object);
        httpContext.SetupGet(c => c.Response).Returns(response.Object);

        return new RequestContext(httpContext.Object, new RouteData());
    }

    private static HtmlHelper CreateHtmlHelper(RequestContext requestContext)
    {
        var viewDataContainer = new Mock<IViewDataContainer>();
        viewDataContainer
            .SetupGet(container => container.ViewData)
            .Returns(new ViewDataDictionary());
        var viewContext = new ViewContext
        {
            RequestContext = requestContext,
            ViewData = new ViewDataDictionary()
        };

        return new HtmlHelper(viewContext, viewDataContainer.Object);
    }

    private static string ReadFileInfo(Microsoft.Extensions.FileProviders.IFileInfo fileInfo)
    {
        Assert.True(fileInfo.Exists);
        using var stream = fileInfo.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "AbpBundlingParityTests",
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
