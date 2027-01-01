using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.Minify.Scripts;
using Volo.Abp.Minify.Styles;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class BundlingManagerTests
{
    [Fact]
    public async Task Mode_None_Should_Return_Raw_Files_Without_Bundling()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Test", bundle => bundle.AddFiles(
                    "~/Content/a.js",
                    "https://cdn.example.com/lib.js"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/a.js"] = "var a = 1;"
            }
        );

        var manager = environment.CreateManager();
        var files = await manager.GetScriptBundleFilesAsync("Test");

        Assert.Equal(2, files.Count);
        Assert.Equal("~/Content/a.js", files[0].FileName);
        Assert.False(files[0].IsExternalFile);
        Assert.Equal("https://cdn.example.com/lib.js", files[1].FileName);
        Assert.True(files[1].IsExternalFile);
        Assert.IsType<AbpBundleManager>(manager);
        var bundleManager = (AbpBundleManager)manager;
        Assert.False(bundleManager.IsBundlingEnabled());
        Assert.False(bundleManager.IsMinificationEnabled());
    }

    [Fact]
    public async Task Bundle_Should_Combine_Local_Files_And_Separate_External_Files()
    {
        const string sourceA = "var a = 1 // keep comment";
        const string sourceB = "var b = 2;";
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add("Test", bundle => bundle.AddFiles(
                    "~/Content/a.js",
                    "https://cdn.example.com/lib.js",
                    "~/Content/b.js"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/a.js"] = sourceA,
                ["Content/b.js"] = sourceB
            }
        );

        var manager = environment.CreateManager();
        var files = await manager.GetScriptBundleFilesAsync("Test");

        Assert.Equal(3, files.Count);
        Assert.StartsWith("/__bundles/Test.", files[0].FileName);
        Assert.EndsWith(".js", files[0].FileName);
        Assert.Equal("https://cdn.example.com/lib.js", files[1].FileName);
        Assert.True(files[1].IsExternalFile);
        Assert.StartsWith("/__bundles/Test.", files[2].FileName);
        Assert.NotEqual(files[0].FileName, files[2].FileName);

        Assert.True(environment.Store.TryGet(files[0].FileName, out var firstContent));
        Assert.Contains(sourceA, firstContent);
        Assert.Contains("keep comment", firstContent);
        Assert.EndsWith(";", firstContent!.TrimEnd());

        Assert.True(environment.Store.TryGet(files[2].FileName, out var secondContent));
        Assert.Contains(sourceB, secondContent);
    }

    [Fact]
    public async Task Base_Bundles_Should_Be_Included_Before_Derived_Bundles()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Base", bundle => bundle.AddFiles("~/Content/base.js"));
                options.ScriptBundles.Add("Main", bundle =>
                {
                    bundle.AddBaseBundles("Base").AddFiles("~/Content/main.js");
                });
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Main");

        Assert.Equal(
            new[] { "~/Content/base.js", "~/Content/main.js" },
            files.Select(file => file.FileName).ToArray()
        );
    }

    [Fact]
    public async Task Contributors_Should_Run_Pre_Configure_Post_And_Dynamic_Phases_In_Order()
    {
        var events = new List<string>();
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Layered", bundle => bundle.AddContributors(
                    new RecordingContributor("1", events),
                    new RecordingContributor("2", events)
                ));
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Layered");

        Assert.Equal(
            new[]
            {
                "pre1", "pre2",
                "configure1", "configure2",
                "post1", "post2",
                "dynamic1", "dynamic2"
            },
            events
        );
        Assert.Equal(
            new[]
            {
                "~/pre-1.js",
                "~/pre-2.js",
                "~/configure-1.js",
                "~/configure-2.js",
                "~/post-1.js",
                "~/post-2.js",
                "~/dynamic-1.js",
                "~/dynamic-2.js"
            },
            files.Select(file => file.FileName).ToArray()
        );
    }

    [Fact]
    public async Task Contributor_Extensions_Should_Be_Inserted_After_Their_Target()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Extended", bundle => bundle.AddContributors(
                    new BundlingConfigurationTests.DependencyContributor(),
                    new BundleFileContributor("~/Content/main.js")
                ));
            },
            configureServices: services =>
            {
                services.Configure<AbpBundleContributorOptions>(options =>
                {
                    options.Extensions<BundlingConfigurationTests.DependencyContributor>()
                        .AddFiles("~/Content/extension.js");
                });
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Extended");

        Assert.Equal(
            new[] { "~/Content/extension.js", "~/Content/main.js" },
            files.Select(file => file.FileName).ToArray()
        );
    }

    [Fact]
    public async Task ExistingFilesBundleContributor_Should_Only_Add_Existing_Files()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("Existing", bundle => bundle.AddContributors(
                    new ExistingFilesBundleContributor(
                        "~/Content/exists.js",
                        "~/Content/missing.js"
                    )
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/exists.js"] = "var exists = true;"
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Existing");

        Assert.Equal("~/Content/exists.js", Assert.Single(files).FileName);
    }

    [Fact]
    public async Task Dynamic_Resources_Should_Be_Returned_After_The_Bundle()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add("Dynamic", bundle => bundle.AddContributors(
                    new BundleFileContributor("~/Content/main.js"),
                    new DynamicResourceContributor("~/Content/dynamic.js")
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/main.js"] = "var main = true;"
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Dynamic");

        Assert.Equal(2, files.Count);
        Assert.StartsWith("/__bundles/Dynamic.", files[0].FileName);
        Assert.Equal("~/Content/dynamic.js", files[1].FileName);
    }

    [Fact]
    public async Task BundleAndMinify_Should_Minify_Unminified_Scripts()
    {
        const string source =
            "// a comment that should be removed\n" +
            "var longVariableName = 1;\n" +
            "function longFunctionName(value) {\n" +
            "    return longVariableName + value;\n" +
            "}\n";
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.BundleAndMinify;
                options.ScriptBundles.Add("Min", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            files: new Dictionary<string, string> { ["Content/site.js"] = source }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Min");

        Assert.True(environment.Store.TryGet(Assert.Single(files).FileName, out var content));
        Assert.NotNull(content);
        Assert.True(content!.Length < source.Length);
        Assert.DoesNotContain("a comment that should be removed", content);
    }

    [Fact]
    public async Task BundleAndMinify_Should_Prefer_PreMinified_File()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.BundleAndMinify;
                options.ScriptBundles.Add("Min", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            files: new Dictionary<string, string>
            {
                ["Content/site.js"] = "var originalWithLongName = 1; // comment",
                ["Content/site.min.js"] = "var a=1;"
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Min");

        Assert.True(environment.Store.TryGet(Assert.Single(files).FileName, out var content));
        Assert.Contains("var a=1;", content);
        Assert.DoesNotContain("originalWithLongName", content);
    }

    [Fact]
    public async Task MinificationIgnoredFiles_Should_Keep_Original_Script()
    {
        const string source = "var  x  =  1; // keep spacing";
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.BundleAndMinify;
                options.MinificationIgnoredFiles.Add("~/Content/site.js");
                options.ScriptBundles.Add("Min", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            files: new Dictionary<string, string> { ["Content/site.js"] = source }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Min");

        Assert.True(environment.Store.TryGet(Assert.Single(files).FileName, out var content));
        Assert.Contains(source, content);
    }

    [Fact]
    public async Task MinificationFailure_Should_Fall_Back_To_Original_Scripts_And_Styles()
    {
        const string script = "var  x  =  1; // keep spacing";
        const string style = "body { color:  red; }";
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.BundleAndMinify;
                options.ScriptBundles.Add("MinScripts", bundle => bundle.AddFiles("~/Content/site.js"));
                options.StyleBundles.Add("MinStyles", bundle => bundle.AddFiles("~/Content/site.css"));
            },
            files: new Dictionary<string, string>
            {
                ["Content/site.js"] = script,
                ["Content/site.css"] = style
            },
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Transient<IJavascriptMinifier, ThrowingJavascriptMinifier>());
                services.Replace(ServiceDescriptor.Transient<ICssMinifier, ThrowingCssMinifier>());
            }
        );

        var manager = environment.CreateManager();
        var scripts = await manager.GetScriptBundleFilesAsync("MinScripts");
        var styles = await manager.GetStyleBundleFilesAsync("MinStyles");

        Assert.True(environment.Store.TryGet(Assert.Single(scripts).FileName, out var scriptContent));
        Assert.Contains(script, scriptContent);
        Assert.True(environment.Store.TryGet(Assert.Single(styles).FileName, out var styleContent));
        Assert.Contains(style, styleContent);
    }

    [Fact]
    public async Task Style_Bundle_Should_Adjust_Relative_Css_Urls()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.StyleBundles.Add("Styles", bundle => bundle.AddFiles(
                    "~/Content/styles/site.css"
                ));
            },
            files: new Dictionary<string, string>
            {
                ["Content/styles/site.css"] =
                    "body { background: url(\"../images/bg.png?v=1\"); }\n" +
                    ".root { background: url(\"/root.png\"); }\n" +
                    ".data { background: url(data:image/png;base64,abc); }\n"
            }
        );

        var files = await environment.CreateManager().GetStyleBundleFilesAsync("Styles");

        Assert.True(environment.Store.TryGet(Assert.Single(files).FileName, out var content));
        Assert.Contains("url(\"../Content/images/bg.png?v=1\")", content);
        Assert.Contains("url(\"/root.png\")", content);
        Assert.Contains("url(data:image/png;base64,abc)", content);
    }

    [Fact]
    public async Task BundleCache_Should_Reuse_Generated_Content()
    {
        var provider = new TestWebRootFileProvider(new Dictionary<string, string>
        {
            ["Content/site.js"] = "var cached = true;"
        });
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.ScriptBundles.Add("Cached", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            fileProvider: provider
        );

        var first = await environment.CreateManager().GetScriptBundleFilesAsync("Cached");
        var second = await environment.CreateManager().GetScriptBundleFilesAsync("Cached");

        Assert.Equal(first[0].FileName, second[0].FileName);
        Assert.Equal(1, provider.GetFileInfoCallCount);
    }

    [Fact]
    public async Task WatchSourceFiles_Should_Invalidate_Cache_And_Store_When_Source_Changes()
    {
        var provider = new TestWebRootFileProvider(new Dictionary<string, string>
        {
            ["Content/site.js"] = "var version = 1;"
        });
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.WatchSourceFiles = true;
                options.ScriptBundles.Add("Watched", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            fileProvider: provider
        );

        var manager = environment.CreateManager();
        var first = await manager.GetScriptBundleFilesAsync("Watched");
        var bundlePath = first[0].FileName;
        Assert.True(environment.Store.TryGet(bundlePath, out var firstContent));
        Assert.Contains("var version = 1;", firstContent);

        provider.Change("~/Content/site.js", "var version = 2;");
        for (var i = 0; i < 50 && environment.Store.TryGet(bundlePath, out _); i++)
        {
            Thread.Sleep(10);
        }

        Assert.False(environment.Store.TryGet(bundlePath, out _));

        var second = await manager.GetScriptBundleFilesAsync("Watched");
        Assert.Equal(bundlePath, second[0].FileName);
        Assert.True(environment.Store.TryGet(bundlePath, out var secondContent));
        Assert.Contains("var version = 2;", secondContent);
    }

    [Fact]
    public async Task WatchSourceFiles_Disabled_Should_Keep_Cached_Content()
    {
        var provider = new TestWebRootFileProvider(new Dictionary<string, string>
        {
            ["Content/site.js"] = "var version = 1;"
        });
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.WatchSourceFiles = false;
                options.ScriptBundles.Add("Unwatched", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            fileProvider: provider
        );

        var manager = environment.CreateManager();
        var first = await manager.GetScriptBundleFilesAsync("Unwatched");
        var bundlePath = first[0].FileName;

        provider.Change("~/Content/site.js", "var version = 2;");

        Assert.True(environment.Store.TryGet(bundlePath, out var content));
        Assert.Contains("var version = 1;", content);

        var second = await manager.GetScriptBundleFilesAsync("Unwatched");
        Assert.Equal(bundlePath, second[0].FileName);
        Assert.Equal(1, provider.GetFileInfoCallCount);
    }

    [Fact]
    public async Task Mode_Auto_Should_Use_Environment_To_Enable_Or_Disable_Bundling()
    {
        var previousAspNetCore = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var previousDotNet = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        try
        {
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

            using var environment = new BundlingTestEnvironment(
                configureOptions: options =>
                {
                    options.Mode = BundlingMode.Auto;
                    options.ScriptBundles.Add("Auto", bundle => bundle.AddFiles("~/Content/site.js"));
                },
                files: new Dictionary<string, string>
                {
                    ["Content/site.js"] = "var auto = true;"
                }
            );

            var manager = environment.CreateManager();
            var developmentFiles = await manager.GetScriptBundleFilesAsync("Auto");
            Assert.Equal("~/Content/site.js", Assert.Single(developmentFiles).FileName);

            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");

            var productionFiles = await manager.GetScriptBundleFilesAsync("Auto");
            Assert.StartsWith("/__bundles/Auto.", Assert.Single(productionFiles).FileName);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previousAspNetCore);
            Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", previousDotNet);
        }
    }

    [Fact]
    public async Task Custom_BundleFolderName_Should_Be_Used()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.Bundle;
                options.BundleFolderName = "assets/bundles";
                options.ScriptBundles.Add("Custom", bundle => bundle.AddFiles("~/Content/site.js"));
            },
            files: new Dictionary<string, string>
            {
                ["Content/site.js"] = "var custom = true;"
            }
        );

        var files = await environment.CreateManager().GetScriptBundleFilesAsync("Custom");

        var path = Assert.Single(files).FileName;
        Assert.StartsWith("/assets/bundles/Custom.", path);
        Assert.True(environment.Store.TryGet(path, out _));
    }

    private sealed class RecordingContributor : BundleContributor
    {
        private readonly string _name;
        private readonly List<string> _events;

        public RecordingContributor(string name, List<string> events)
        {
            _name = name;
            _events = events;
        }

        public override void PreConfigureBundle(BundleConfigurationContext context)
        {
            _events.Add("pre" + _name);
            context.Files.Add(new BundleFile($"~/pre-{_name}.js"));
        }

        public override void ConfigureBundle(BundleConfigurationContext context)
        {
            _events.Add("configure" + _name);
            context.Files.Add(new BundleFile($"~/configure-{_name}.js"));
        }

        public override void PostConfigureBundle(BundleConfigurationContext context)
        {
            _events.Add("post" + _name);
            context.Files.Add(new BundleFile($"~/post-{_name}.js"));
        }

        public override void ConfigureDynamicResources(BundleConfigurationContext context)
        {
            _events.Add("dynamic" + _name);
            context.Files.Add(new BundleFile($"~/dynamic-{_name}.js"));
        }
    }

    private sealed class DynamicResourceContributor : BundleContributor
    {
        private readonly string _file;

        public DynamicResourceContributor(string file)
        {
            _file = file;
        }

        public override void ConfigureDynamicResources(BundleConfigurationContext context)
        {
            context.Files.Add(new BundleFile(_file));
        }
    }
}
