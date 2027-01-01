using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.Modularity;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class BundlingConfigurationTests
{
    [Fact]
    public void BundleConfigurationCollection_Should_Support_Add_TryAdd_Configure_And_ConfigureAll()
    {
        var bundles = new BundleConfigurationCollection();

        bundles.Add("Existing", bundle => bundle.AddFiles("~/first.js"));
        Assert.Throws<AbpException>(() =>
            bundles.Add("Existing", bundle => bundle.AddFiles("~/duplicate.js"))
        );

        bundles.Configure("Existing", bundle => bundle.AddFiles("~/configured.js"));
        bundles.Configure("Lazy", bundle => bundle.AddFiles("~/lazy-configured.js"));
        bundles.ConfigureAll(bundle => bundle.AddFiles("~/all.js"));

        bundles.Add("Lazy", bundle => bundle.AddFiles("~/lazy-initial.js"));

        Assert.False(bundles.TryAdd("Lazy", bundle => bundle.AddFiles("~/ignored.js")));
        Assert.True(
            bundles.TryAdd(
                "Lazy",
                bundle => bundle.AddFiles("~/overridden.js"),
                overrideIfExists: true
            )
        );
        bundles.Configure("Lazy", bundle => bundle.AddFiles("~/after-override.js"));

        var existingFiles = bundles.Get("Existing").Contributors
            .GetAll()
            .OfType<BundleFileContributor>()
            .SelectMany(contributor => contributor.Files)
            .Select(file => file.FileName)
            .ToArray();

        Assert.Equal(
            new[] { "~/first.js", "~/configured.js", "~/all.js" },
            existingFiles
        );

        var lazyFiles = bundles.Get("Lazy").Contributors
            .GetAll()
            .OfType<BundleFileContributor>()
            .SelectMany(contributor => contributor.Files)
            .Select(file => file.FileName)
            .ToArray();

        Assert.Equal(
            new[]
            {
                "~/overridden.js",
                "~/lazy-configured.js",
                "~/all.js",
                "~/after-override.js"
            },
            lazyFiles
        );

        Assert.Throws<AbpException>(() => bundles.Get("Missing"));
        Assert.True(bundles.TryGet("Existing", out _));
        Assert.False(bundles.TryGet("Missing", out _));
    }

    [Fact]
    public void BundleConfiguration_Should_Add_BaseBundles_And_Contributors()
    {
        var bundle = new BundleConfiguration("Main");
        bundle
            .AddFiles("~/a.js")
            .AddExternalFiles("https://cdn.example.com/lib.js")
            .AddBaseBundles("Base");

        Assert.Single(bundle.BaseBundles);
        Assert.Equal("Base", bundle.BaseBundles[0]);
        Assert.Equal(2, bundle.Contributors.GetAll().OfType<BundleFileContributor>().Count());
    }

    [Fact]
    public void ContributorCollection_Should_Resolve_DependsOn_And_Remove_Files()
    {
        var contributors = new BundleContributorCollection();
        contributors.Add(new DependentContributor());

        var all = contributors.GetAll();
        Assert.Equal(2, all.Count);
        Assert.IsType<DependencyContributor>(all[0]);
        Assert.IsType<DependentContributor>(all[1]);

        contributors.AddFiles("~/a.js", "~/b.js", "~/c.js");
        contributors.RemoveFile("~/b.js");
        contributors.RemoveFile(fileName => fileName.EndsWith("c.js"));

        var remaining = contributors
            .GetAll()
            .OfType<BundleFileContributor>()
            .SelectMany(contributor => contributor.Files)
            .Select(file => file.FileName)
            .ToArray();

        Assert.Equal(new[] { "~/a.js" }, remaining);
    }

    [Fact]
    public void ContributorCollection_Should_Replace_Contributors()
    {
        var contributors = new BundleContributorCollection();
        contributors.Add<FirstContributor>();
        contributors.Replace<FirstContributor, SecondContributor>();

        Assert.IsType<SecondContributor>(Assert.Single(contributors.GetAll()));

        contributors.Replace(typeof(SecondContributor), typeof(FirstContributor), includeDependencies: true);
        Assert.IsType<FirstContributor>(Assert.Single(contributors.GetAll()));
    }

    [Fact]
    public void BundlingMode_Defaults_Should_Match_Modern_Abp()
    {
        var options = new AbpBundlingOptions();

        Assert.Equal(BundlingMode.Auto, options.Mode);
        Assert.Equal("__bundles", options.BundleFolderName);
        Assert.True(options.WatchSourceFiles);
        Assert.False(options.DeferScriptsByDefault);
        Assert.False(options.PreloadStylesByDefault);
        Assert.Empty(options.MinificationIgnoredFiles);
        Assert.Empty(options.DeferScripts);
        Assert.Empty(options.PreloadStyles);
        Assert.NotNull(options.StyleBundles);
        Assert.NotNull(options.ScriptBundles);
        Assert.NotNull(options.Parameters);
        Assert.NotNull(options.GlobalAssets);
        Assert.False(options.GlobalAssets.Enabled);
        Assert.Equal("global.js", options.GlobalAssets.JavaScriptFileName);
        Assert.Equal("global.css", options.GlobalAssets.CssFileName);
    }

    [Fact]
    public async Task BundleConfigurationContext_Should_Expose_Service_Provider_And_Parameters()
    {
        using var environment = new BundlingTestEnvironment();
        var parameters = new BundleParameterDictionary { ["key"] = "value" };
        var context = new BundleConfigurationContext(
            environment.Services,
            environment.Services.GetRequiredService<IAbpWebRootFileProvider>(),
            parameters
        );

        Assert.Same(environment.Services, context.ServiceProvider);
        Assert.Equal("value", context.Parameters["key"]);
        Assert.NotNull(context.LazyServiceProvider);
        Assert.NotNull(context.FileProvider);
        await Task.CompletedTask;
    }

    public class DependencyContributor : BundleContributor
    {
    }

    [DependsOn(typeof(DependencyContributor))]
    public class DependentContributor : BundleContributor
    {
    }

    public class FirstContributor : BundleContributor
    {
    }

    [DependsOn(typeof(DependencyContributor))]
    public class SecondContributor : BundleContributor
    {
    }
}
