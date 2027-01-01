using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.Localization;
using Volo.Abp.Localization;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class RequestCultureResolverTests
{
    private static async Task<AbpRequestCultureResult> ResolveAsync(
        IAbpApplicationWithInternalServiceProvider app,
        OwinContext context)
    {
        var resolver = app.ServiceProvider.GetRequiredService<IAbpRequestCultureResolver>();
        return await resolver.ResolveAsync(context);
    }

    [Fact]
    public async Task Should_Resolve_Culture_From_Query_String()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "Abp.Localization.CultureName=fr"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("fr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Culture_From_Header()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext();
        context.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "zh-Hans";

        var result = await ResolveAsync(app, context);

        Assert.Equal("zh-Hans", result.Culture.Name);
        Assert.Equal("zh-Hans", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Header, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Culture_From_Cookie()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext();
        context.Request.Headers["Cookie"] =
            AbpAspNetConsts.DefaultCultureNameKey + "=tr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Culture_From_Accept_Language_With_Quality()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            acceptLanguage: "de-DE,de;q=0.9,fr;q=0.8,tr;q=0.95"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.BrowserLanguage, result.Source);
    }

    [Fact]
    public async Task Should_Fall_Back_To_Parent_Culture_For_Accept_Language()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            acceptLanguage: "en-US,en;q=0.9"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("en", result.Culture.Name);
        Assert.Equal("en", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.BrowserLanguage, result.Source);
    }

    [Fact]
    public async Task Should_Ignore_Wildcard_And_Zero_Quality_Accept_Language_Entries()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            acceptLanguage: "*,fr;q=0,tr;q=0.1"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.BrowserLanguage, result.Source);
    }

    [Fact]
    public async Task Should_Respect_Request_Source_Precedence()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "Abp.Localization.CultureName=fr",
            acceptLanguage: "tr"
        );
        context.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "tr";
        context.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultCultureNameKey + "=tr";

        var queryResult = await ResolveAsync(app, context);
        Assert.Equal("fr", queryResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, queryResult.Source);

        var withoutQuery = OwinTestHelper.CreateContext(acceptLanguage: "tr");
        withoutQuery.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "fr";
        withoutQuery.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultCultureNameKey + "=tr";

        var headerResult = await ResolveAsync(app, withoutQuery);
        Assert.Equal("fr", headerResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Header, headerResult.Source);

        var withoutHeader = OwinTestHelper.CreateContext(acceptLanguage: "tr");
        withoutHeader.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultCultureNameKey + "=fr";

        var cookieResult = await ResolveAsync(app, withoutHeader);
        Assert.Equal("fr", cookieResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, cookieResult.Source);
    }

    [Fact]
    public async Task Should_Fall_Through_When_Request_Culture_Is_Not_Supported()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "Abp.Localization.CultureName=de",
            acceptLanguage: "tr"
        );
        context.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "fr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Header, result.Source);
    }

    [Fact]
    public async Task Should_Use_Default_Language_Setting_When_No_Request_Source_Matches()
    {
        using var app = TestAppHelper.Create(
            settings: new Dictionary<string, string?>
            {
                ["Settings:" + LocalizationSettingNames.DefaultLanguage] = "fr"
            }
        );
        app.Initialize();

        var result = await ResolveAsync(app, OwinTestHelper.CreateContext());

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("fr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.DefaultLanguageSetting, result.Source);
    }

    [Fact]
    public async Task Should_Parse_Culture_And_UiCulture_From_Default_Language_Setting()
    {
        using var app = TestAppHelper.Create(
            settings: new Dictionary<string, string?>
            {
                ["Settings:" + LocalizationSettingNames.DefaultLanguage] = "fr;tr"
            }
        );
        app.Initialize();

        var result = await ResolveAsync(app, OwinTestHelper.CreateContext());

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.DefaultLanguageSetting, result.Source);
    }

    [Fact]
    public async Task Should_Fall_Back_To_First_Supported_Language_When_Default_Language_Is_Unsupported()
    {
        using var app = TestAppHelper.Create(
            settings: new Dictionary<string, string?>
            {
                ["Settings:" + LocalizationSettingNames.DefaultLanguage] = "de"
            }
        );
        app.Initialize();

        var result = await ResolveAsync(app, OwinTestHelper.CreateContext());

        Assert.Equal("en", result.Culture.Name);
        Assert.Equal("en", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Fallback, result.Source);
    }

    [Fact]
    public async Task Should_Use_First_Supported_Language_As_Fallback_When_Default_Setting_Is_Disabled()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpAspNetLocalizationOptions>(options =>
            {
                options.EnableDefaultLanguageSetting = false;
            });
        });
        app.Initialize();

        var result = await ResolveAsync(app, OwinTestHelper.CreateContext());

        Assert.Equal("en", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Fallback, result.Source);
    }

    [Fact]
    public async Task Should_Use_Configured_Fallback_Culture_When_There_Are_No_Languages()
    {
        using var app = TestAppHelper.Create<AbpAspNetNoLanguageTestModule>(services =>
        {
            services.Configure<AbpAspNetLocalizationOptions>(options =>
            {
                options.EnableDefaultLanguageSetting = false;
                options.FallbackCulture = "fr";
            });
        });
        app.Initialize();

        var result = await ResolveAsync(app, OwinTestHelper.CreateContext());

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("fr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Fallback, result.Source);
    }

    [Fact]
    public async Task Should_Not_Validate_Against_Languages_When_There_Are_No_Languages()
    {
        using var app = TestAppHelper.Create<AbpAspNetNoLanguageTestModule>();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "Abp.Localization.CultureName=tr"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, result.Source);
    }

    [Fact]
    public async Task Should_Respect_Custom_Culture_Key()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpAspNetLocalizationOptions>(options =>
            {
                options.CultureName = "culture";
            });
        });
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "culture=tr&Abp.Localization.CultureName=fr"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Modern_Culture_And_UiCulture_Query_Keys()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            queryString: "culture=fr&ui-culture=tr"
        );

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Culture_From_Route_Only_When_Enabled()
    {
        using var disabledApp = TestAppHelper.Create();
        disabledApp.Initialize();

        var disabledResult = await ResolveAsync(
            disabledApp,
            OwinTestHelper.CreateContext(
                path: "/tr/Home/Index",
                acceptLanguage: "fr"
            )
        );

        Assert.Equal("fr", disabledResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.BrowserLanguage, disabledResult.Source);

        using var enabledApp = TestAppHelper.Create(services =>
        {
            services.Configure<AbpRequestLocalizationOptions>(options =>
            {
                options.UseRouteBasedCulture = true;
            });
        });
        enabledApp.Initialize();

        var enabledResult = await ResolveAsync(
            enabledApp,
            OwinTestHelper.CreateContext(path: "/tr/Home/Index")
        );

        Assert.Equal("tr", enabledResult.Culture.Name);
        Assert.Equal("tr", enabledResult.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Route, enabledResult.Source);
    }

    [Fact]
    public async Task Should_Respect_Query_Route_And_Cookie_Precedence()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpRequestLocalizationOptions>(options =>
            {
                options.UseRouteBasedCulture = true;
            });
        });
        app.Initialize();

        var queryContext = OwinTestHelper.CreateContext(
            path: "/tr/Home/Index",
            queryString: "culture=fr"
        );
        queryContext.Request.Headers["Cookie"] =
            AbpAspNetConsts.DefaultCultureNameKey + "=en";

        var queryResult = await ResolveAsync(app, queryContext);
        Assert.Equal("fr", queryResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.QueryString, queryResult.Source);

        var routeContext = OwinTestHelper.CreateContext(path: "/tr/Home/Index");
        routeContext.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "fr";
        routeContext.Request.Headers["Cookie"] =
            AbpAspNetConsts.DefaultCultureNameKey + "=en";

        var routeResult = await ResolveAsync(app, routeContext);
        Assert.Equal("tr", routeResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Route, routeResult.Source);

        var fallbackContext = OwinTestHelper.CreateContext(path: "/unknown/Home/Index");
        fallbackContext.Request.Headers["Cookie"] =
            "Abp.Localization.CultureName=en; " +
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName + "=c=fr|uic=tr";

        var fallbackResult = await ResolveAsync(app, fallbackContext);
        Assert.Equal("en", fallbackResult.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, fallbackResult.Source);
    }

    [Fact]
    public async Task Should_Parse_AspNetCore_Culture_Cookie()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext();
        context.Request.Headers["Cookie"] =
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName + "=c=fr|uic=tr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, result.Source);
    }

    [Fact]
    public async Task Should_Parse_Url_Encoded_AspNetCore_Culture_Cookie()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext();
        context.Request.Headers["Cookie"] =
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName +
            "=c%3Dfr%7Cuic%3Dtr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, result.Source);
    }

    [Fact]
    public async Task Should_Parse_Url_Encoded_Legacy_Culture_Cookie()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var context = OwinTestHelper.CreateContext();
        context.Request.Headers["Cookie"] =
            AbpAspNetConsts.DefaultCultureNameKey + "=fr%3Btr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("fr", result.Culture.Name);
        Assert.Equal("tr", result.UICulture.Name);
        Assert.Equal(AbpRequestCultureSource.Cookie, result.Source);
    }

    [Fact]
    public async Task Should_Not_Resolve_Invalid_Route_Culture()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpRequestLocalizationOptions>(options =>
            {
                options.UseRouteBasedCulture = true;
            });
        });
        app.Initialize();

        var context = OwinTestHelper.CreateContext(
            path: "/enterprise/Home/Index",
            acceptLanguage: "fr"
        );
        context.Request.Headers[AbpAspNetConsts.DefaultCultureNameKey] = "tr";

        var result = await ResolveAsync(app, context);

        Assert.Equal("tr", result.Culture.Name);
        Assert.Equal(AbpRequestCultureSource.Header, result.Source);
    }

    [Fact]
    public async Task Should_Resolve_Supported_Culture_Names_For_Language_Switch()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var resolver = app.ServiceProvider.GetRequiredService<IAbpRequestCultureResolver>();

        var culture = await resolver.ResolveCultureAsync("fr");
        var parentCulture = await resolver.ResolveCultureAsync("fr-CA");
        var unsupported = await resolver.ResolveCultureAsync("de");
        var uiCulture = await resolver.ResolveCultureAsync("tr", uiCulture: true);

        Assert.Equal("fr", culture?.Name);
        Assert.Equal("fr", parentCulture?.Name);
        Assert.Null(unsupported);
        Assert.Equal("tr", uiCulture?.Name);
    }
}
