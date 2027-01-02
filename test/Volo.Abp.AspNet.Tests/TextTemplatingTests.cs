using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Tests.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.TextTemplating;
using Volo.Abp.TextTemplating.Scriban;
using Volo.Abp.VirtualFileSystem;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

[DependsOn(typeof(AbpAspNetModule), typeof(AbpTextTemplatingScribanModule))]
public class TextTemplatingTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
            options.Languages.Add(new LanguageInfo("tr", "tr", "Turkish"));
            options.Resources
                .Add<TextTemplatingTestResource>("en")
                .AddVirtualJson("/Localization/TextTemplatingTest");
        });

        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<TextTemplatingTestModule>();
        });
    }
}

public class TestTemplateDefinitionProvider : TemplateDefinitionProvider
{
    public override void Define(ITemplateDefinitionContext context)
    {
        context.Add(
            new TemplateDefinition("Hello")
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
                .WithVirtualFilePath("/Templates/Hello.tpl", isInlineLocalized: true)
        );

        context.Add(
            new TemplateDefinition("EmailLayout", isLayout: true)
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
                .WithVirtualFilePath("/Templates/EmailLayout.tpl", isInlineLocalized: true)
        );

        context.Add(
            new TemplateDefinition("WelcomeEmail", layout: "EmailLayout")
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
                .WithVirtualFilePath("/Templates/Welcome", isInlineLocalized: false)
        );

        context.Add(
            new TemplateDefinition("PasswordReset", typeof(TextTemplatingTestResource))
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
                .WithVirtualFilePath("/Templates/PasswordReset.tpl", isInlineLocalized: true)
        );

        context.Add(
            new TemplateDefinition("GlobalContext")
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
                .WithVirtualFilePath("/Templates/Global.tpl", isInlineLocalized: true)
        );

        context.Add(
            new TemplateDefinition("Inline")
                .WithRenderEngine(ScribanTemplateRenderingEngine.EngineName)
        );
    }
}

public class InlineTemplateContentContributor : ITemplateContentContributor, ITransientDependency
{
    public Task<string?> GetOrNullAsync(TemplateContentContributorContext context)
    {
        return Task.FromResult<string?>(
            context.TemplateDefinition.Name == "Inline"
                ? "Inline {{model.value}}"
                : null
        );
    }
}

public class TextTemplatingTests
{
    [Fact]
    public async Task Renderer_And_ContentProvider_Should_Use_Vfs_And_Scriban()
    {
        using var app = TestAppHelper.Create<TextTemplatingTestModule>();
        app.Initialize();

        var renderer = app.ServiceProvider.GetRequiredService<ITemplateRenderer>();
        var contentProvider = app.ServiceProvider.GetRequiredService<ITemplateContentProvider>();

        var content = await contentProvider.GetContentOrNullAsync("Hello");
        Assert.Equal("Hello {{model.name}} :)", content);

        var result = await renderer.RenderAsync("Hello", new { Name = "John" });
        Assert.Equal("Hello John :)", result);
    }

    [Fact]
    public async Task Layout_Culture_And_Multiple_Culture_Files_Should_Render()
    {
        using var app = TestAppHelper.Create<TextTemplatingTestModule>();
        app.Initialize();

        var renderer = app.ServiceProvider.GetRequiredService<ITemplateRenderer>();

        var english = await renderer.RenderAsync(
            "WelcomeEmail",
            new { Name = "John" },
            cultureName: "en"
        );
        Assert.Equal(
            "<!DOCTYPE html><html lang=\"en\" dir=\"ltr\"><body>Welcome John (en)</body></html>",
            english
        );

        var turkish = await renderer.RenderAsync(
            "WelcomeEmail",
            new { Name = "John" },
            cultureName: "tr"
        );
        Assert.Equal(
            "<!DOCTYPE html><html lang=\"tr\" dir=\"ltr\"><body>Merhaba John (tr)</body></html>",
            turkish
        );
    }

    [Fact]
    public async Task Inline_Localization_Global_Context_And_Inline_Contributor_Should_Render()
    {
        using var app = TestAppHelper.Create<TextTemplatingTestModule>();
        app.Initialize();

        var renderer = app.ServiceProvider.GetRequiredService<ITemplateRenderer>();

        var localized = await renderer.RenderAsync(
            "PasswordReset",
            new { Name = "john", Link = "https://example.test/reset" },
            cultureName: "en"
        );
        Assert.Equal(
            "<a title=\"Reset password\" href=\"https://example.test/reset\">Hi john</a>",
            localized
        );

        var global = await renderer.RenderAsync(
            "GlobalContext",
            globalContext: new Dictionary<string, object> { ["value"] = "TEST VALUE" }
        );
        Assert.Equal("Value: TEST VALUE", global);

        var inline = await renderer.RenderAsync("Inline", new { Value = "inline model" });
        Assert.Equal("Inline inline model", inline);
    }
}
