using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Moq;
using Volo.Abp.AspNet.Localization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.UI.Navigation;
using Volo.Abp.AspNet.Mvc.Web;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Localization;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class UrlBasedLocalizationTests
{
    private const string DefaultRouteName = "UrlBasedLocalizationTestDefault";

    [Fact]
    public void Culture_Route_Should_Be_Registered_Only_When_Route_Based_Culture_Is_Enabled()
    {
        using (MvcTestOwinHost.Create())
        {
            Assert.DoesNotContain(
                RouteTable.Routes.OfType<Route>(),
                route => route.Url == "{culture}/{controller}/{action}/{id}"
            );
            Assert.Contains(
                RouteTable.Routes.OfType<Route>(),
                route => route.Url == "Abp/Languages/{action}"
            );
        }

        using (MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            )))
        {
            var cultureRoute = Assert.Single(
                RouteTable.Routes.OfType<Route>(),
                route => route.Url == "{culture}/{controller}/{action}/{id}"
            );
            Assert.IsType<AbpCultureRouteConstraint>(
                cultureRoute.Constraints["culture"]
            );
            Assert.Equal("Home", cultureRoute.Defaults["controller"]);
            Assert.Equal("Index", cultureRoute.Defaults["action"]);
            Assert.Contains(
                RouteTable.Routes.OfType<Route>(),
                route => route.Url == "Abp/Languages/{action}"
            );
        }

        Assert.DoesNotContain(
            RouteTable.Routes.OfType<Route>(),
            route => route.Url == "{culture}/{controller}/{action}/{id}"
        );
        Assert.DoesNotContain(
            RouteTable.Routes.OfType<Route>(),
            route => route.Url == "Abp/Languages/{action}"
        );
    }

    [Fact]
    public void Culture_Route_Should_Match_Configured_Culture_And_Fall_Through_Invalid_One()
    {
        RouteTable.Routes.MapRoute(
            DefaultRouteName,
            "{controller}/{action}/{id}",
            new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        try
        {
            using var host = MvcTestOwinHost.Create(configureServices: services =>
                services.Configure<AbpRequestLocalizationOptions>(options =>
                    options.UseRouteBasedCulture = true
                ));

            var validData = RouteTable.Routes.GetRouteData(
                CreateRoutingHttpContext("/fr/Books/Index")
            );
            Assert.NotNull(validData);
            Assert.Equal("fr", validData!.Values["culture"]);
            Assert.Equal("Books", validData.Values["controller"]);
            Assert.Equal("Index", validData.Values["action"]);

            var invalidData = RouteTable.Routes.GetRouteData(
                CreateRoutingHttpContext("/enterprise/Books/Index")
            );
            Assert.NotNull(invalidData);
            Assert.Null(invalidData!.Values["culture"]);
            Assert.Equal("enterprise", invalidData.Values["controller"]);
            Assert.Equal("Books", invalidData.Values["action"]);
        }
        finally
        {
            var route = RouteTable.Routes[DefaultRouteName];
            if (route != null)
            {
                RouteTable.Routes.Remove(route);
            }
        }
    }

    [Fact]
    public void Culture_Route_Constraint_Should_Match_Configured_Cultures()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new AbpLocalizationOptions());
        options.Value.Languages.Add(new LanguageInfo("en", "en", "English"));
        options.Value.Languages.Add(new LanguageInfo("fr", "fr", "French"));
        var constraint = new AbpCultureRouteConstraint(options);

        Assert.True(constraint.Match(
            null,
            null,
            "culture",
            new RouteValueDictionary { ["culture"] = "FR" },
            RouteDirection.IncomingRequest
        ));
        Assert.False(constraint.Match(
            null,
            null,
            "culture",
            new RouteValueDictionary { ["culture"] = "enterprise" },
            RouteDirection.IncomingRequest
        ));
        Assert.False(constraint.Match(
            null,
            null,
            "culture",
            new RouteValueDictionary(),
            RouteDirection.IncomingRequest
        ));

        var emptyOptions = Microsoft.Extensions.Options.Options.Create(new AbpLocalizationOptions());
        var emptyConstraint = new AbpCultureRouteConstraint(emptyOptions);
        Assert.False(emptyConstraint.Match(
            null,
            null,
            "culture",
            new RouteValueDictionary { ["culture"] = "fr" },
            RouteDirection.IncomingRequest
        ));
        Assert.True(emptyConstraint.Match(
            null,
            null,
            "culture",
            new RouteValueDictionary { ["culture"] = "fr" },
            RouteDirection.UrlGeneration
        ));
    }

    [Fact]
    public async Task Controller_Url_Should_Be_Culture_Aware_On_Route_Culture_Requests()
    {
        RouteTable.Routes.MapRoute(
            DefaultRouteName,
            "{controller}/{action}/{id}",
            new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        try
        {
            using (var disabledClient = MvcTestClient.Create("MvcTest", "LocalizationUrls"))
            {
                var disabledResult = await disabledClient.InvokeAsync(
                    OwinTestHelper.CreateContext(path: "/fr/MvcTest/LocalizationUrls")
                );

                Assert.Null(disabledResult.Exception);
                Assert.Equal(
                    "/MvcTest/Simple|/|/MvcTest/Simple|/MvcTest/Simple/7",
                    disabledResult.Response.BodyText
                );
            }

            using var client = MvcTestClient.Create(
                "MvcTest",
                "LocalizationUrls",
                configureServices: services =>
                    services.Configure<AbpRequestLocalizationOptions>(options =>
                        options.UseRouteBasedCulture = true
                    )
            );
            var result = await client.InvokeAsync(
                OwinTestHelper.CreateContext(path: "/fr/MvcTest/LocalizationUrls")
            );

            Assert.Null(result.Exception);
            Assert.Equal(
                "/fr/MvcTest/Simple|/fr|/fr/MvcTest/Simple|/fr/MvcTest/Simple/7",
                result.Response.BodyText
            );
        }
        finally
        {
            var route = RouteTable.Routes[DefaultRouteName];
            if (route != null)
            {
                RouteTable.Routes.Remove(route);
            }
        }
    }

    [Fact]
    public void Prefix_Url_Should_Preserve_External_And_Already_Prefixed_Urls()
    {
        Assert.Equal("~/fr/Books", AbpCultureUrlHelper.PrefixUrl("~/Books", "fr"));
        Assert.Equal("~/fr", AbpCultureUrlHelper.PrefixUrl("~/", "fr"));
        Assert.Equal("~/fr/Books", AbpCultureUrlHelper.PrefixUrl("~/fr/Books", "fr"));
        Assert.Equal("/fr/Books", AbpCultureUrlHelper.PrefixUrl("/Books", "fr"));
        Assert.Equal("/fr", AbpCultureUrlHelper.PrefixUrl("/", "fr"));
        Assert.Equal("/fr/Books", AbpCultureUrlHelper.PrefixUrl("/fr/Books", "fr"));
        Assert.Equal("/fr/Books?x=1#top", AbpCultureUrlHelper.PrefixUrl("/Books?x=1#top", "fr"));
        Assert.Equal("https://example.com/Books", AbpCultureUrlHelper.PrefixUrl("https://example.com/Books", "fr"));
        Assert.Equal("#", AbpCultureUrlHelper.PrefixUrl("#", "fr"));
        Assert.Equal("javascript:void(0)", AbpCultureUrlHelper.PrefixUrl("javascript:void(0)", "fr"));
        Assert.Equal("~/zh-Hans/Books", AbpCultureUrlHelper.PrefixUrl("~/Books", "zh-Hans"));
    }

    [Fact]
    public void WebViewPage_Url_Should_Be_Culture_Aware()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            ));

        var (html, url, viewContext) = CreateHtmlForRouteCulture(
            host.Bootstrapper.ServiceProvider,
            "/fr/Books/Index",
            "fr"
        );
        Assert.Equal("/fr/Books", html.ResolveMenuUrl("~/Books"));
        Assert.Equal("/fr/Books", html.ResolveMenuUrl("~/fr/Books"));
        Assert.Equal("/fr/Books", url.Action("Index", "Books"));
        Assert.Equal("/fr/Books?x=1", url.Action("Index", "Books", new { x = 1 }));
        Assert.Equal("/fr/Books", url.Action("Index"));
        Assert.Equal("/fr/Books/Index", url.Action());
        Assert.Equal("/css/site.css", url.Content("~/css/site.css"));

        var page = new TestWebViewPage { ViewContext = viewContext };
        Assert.NotNull(page.ViewContext.RequestContext);
        Assert.Equal("/fr/Books", page.Url.Action("Index", "Books"));

        var typedPage = new TestTypedWebViewPage { ViewContext = viewContext };
        Assert.Equal("/fr/Books", typedPage.Url.Action("Index", "Books"));
    }

    [Fact]
    public async Task Menu_Manager_Should_Prefix_Menu_Urls_When_Route_Culture_Is_Active()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            );
            services.Configure<AbpNavigationOptions>(options =>
                options.MenuContributors.Add(new LocalizationMenuContributor())
            );
        });

        var owinContext = OwinTestHelper.CreateContext(path: "/fr/Home/Index");
        owinContext.Set(
            AbpAspNetConsts.RequestServicesKey,
            host.Bootstrapper.ServiceProvider
        );
        var accessor = host.Bootstrapper.ServiceProvider
            .GetRequiredService<IOwinContextAccessor>();

        using (accessor.Change(owinContext))
        using (var scope = host.Bootstrapper.ServiceProvider.CreateScope())
        {
            var menuManager = scope.ServiceProvider.GetRequiredService<IMenuManager>();
            var menu = await menuManager.GetAsync(StandardMenus.Main);

            Assert.Equal("~/fr/Home", menu.FindMenuItem("Test.Menu.Home")!.Url);
            Assert.Equal("/fr/Books", menu.FindMenuItem("Test.Menu.Books")!.Url);
            Assert.Equal(
                "~/fr/Admin/Users",
                menu.FindMenuItem("Test.Menu.Users")!.Url
            );
            Assert.Equal(
                "https://example.com/docs",
                menu.FindMenuItem("Test.Menu.External")!.Url
            );
        }
    }

    [Fact]
    public async Task Language_Switch_Should_Set_Cookies_And_Redirect_To_Localized_Url()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            ));

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var controller = ActivatorUtilities.CreateInstance<AbpLanguagesController>(
            scope.ServiceProvider
        );
        var owinContext = OwinTestHelper.CreateContext(
            path: "/en/Books/Index",
            queryString: "returnUrl=%2Fen%2FBooks%2FIndex"
        );
        var httpContext = MvcTestHttpContextFactory.Create(
            owinContext,
            out var responseState
        );
        var routeData = new RouteData();
        routeData.Values["culture"] = "en";
        routeData.Values["controller"] = "Books";
        routeData.Values["action"] = "Index";
        controller.ControllerContext = new ControllerContext(
            new RequestContext(httpContext, routeData),
            controller
        );
        controller.Url = new UrlHelper(controller.ControllerContext.RequestContext);

        var result = await controller.Switch("fr", "fr", "/en/Books/Index");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/fr/Books/Index", redirect.Url);
        var legacyCookie = responseState.Cookies[AbpAspNetConsts.DefaultCultureNameKey];
        var aspNetCoreCookie = responseState.Cookies[
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName
        ];
        Assert.NotNull(legacyCookie);
        Assert.Equal("fr", legacyCookie!.Value);
        Assert.NotNull(aspNetCoreCookie);
        Assert.Equal("c=fr|uic=fr", aspNetCoreCookie!.Value);
        Assert.True(legacyCookie.Expires > DateTime.UtcNow.AddYears(1));
    }

    [Fact]
    public async Task Language_Switch_Should_Replace_Query_String_And_Nested_Culture_Segments()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            ));

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();

        var queryController = CreateLanguagesController(scope.ServiceProvider);
        var queryResult = await queryController.Switch(
            "fr",
            "tr",
            "/home?x=1&culture=zh-Hans&ui-culture=zh-Hans"
        );
        var queryRedirect = Assert.IsType<RedirectResult>(queryResult);
        Assert.Equal("/home?x=1&culture=fr&ui-culture=tr", queryRedirect.Url);

        var nestedController = CreateLanguagesController(scope.ServiceProvider);
        var nestedResult = await nestedController.Switch(
            "fr",
            "fr",
            "/tenant-a/zh-Hans/about"
        );
        var nestedRedirect = Assert.IsType<RedirectResult>(nestedResult);
        Assert.Equal("/tenant-a/fr/about", nestedRedirect.Url);

        var plainController = CreateLanguagesController(scope.ServiceProvider);
        var plainResult = await plainController.Switch("fr", "fr", "/about");
        var plainRedirect = Assert.IsType<RedirectResult>(plainResult);
        Assert.Equal("/about", plainRedirect.Url);

        var queryOnlyController = CreateLanguagesController(scope.ServiceProvider);
        var queryOnlyResult = await queryOnlyController.Switch(
            "fr",
            "fr",
            "/en/Books?x=1#top"
        );
        var queryOnlyRedirect = Assert.IsType<RedirectResult>(queryOnlyResult);
        Assert.Equal("/fr/Books?x=1#top", queryOnlyRedirect.Url);

        var emptyController = CreateLanguagesController(scope.ServiceProvider);
        var emptyResult = await emptyController.Switch("fr", "fr", "");
        var emptyRedirect = Assert.IsType<RedirectResult>(emptyResult);
        Assert.Equal("~/", emptyRedirect.Url);

        var externalController = CreateLanguagesController(scope.ServiceProvider);
        var externalResult = await externalController.Switch(
            "fr",
            "fr",
            "https://example.com/en/Books"
        );
        var externalRedirect = Assert.IsType<RedirectResult>(externalResult);
        Assert.Equal("~/", externalRedirect.Url);
    }

    [Fact]
    public async Task Language_Switch_Should_Reject_Unsupported_Cultures()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpRequestLocalizationOptions>(options =>
                options.UseRouteBasedCulture = true
            ));

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var controller = CreateLanguagesController(scope.ServiceProvider);

        await Assert.ThrowsAsync<AbpValidationException>(
            () => controller.Switch("de", "fr", "/en/Books")
        );
        Assert.Null(
            controller.Response.Cookies[AbpAspNetConsts.DefaultCultureNameKey]
        );
    }

    private static AbpLanguagesController CreateLanguagesController(IServiceProvider services)
    {
        var controller = ActivatorUtilities.CreateInstance<AbpLanguagesController>(services);
        var owinContext = OwinTestHelper.CreateContext(path: "/en/Books");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
        controller.ControllerContext = new ControllerContext(
            new RequestContext(httpContext, new RouteData()),
            controller
        );
        controller.Url = new UrlHelper(controller.ControllerContext.RequestContext);
        return controller;
    }

    private static HttpContextBase CreateRoutingHttpContext(string path)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.AppRelativeCurrentExecutionFilePath).Returns("~" + path);
        request.SetupGet(r => r.PathInfo).Returns(string.Empty);
        request.SetupGet(r => r.Path).Returns(path);
        request.SetupGet(r => r.RawUrl).Returns(path);
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost" + path));

        var httpContext = new Mock<HttpContextBase>();
        httpContext.SetupGet(c => c.Request).Returns(request.Object);
        return httpContext.Object;
    }

    private static (HtmlHelper Html, UrlHelper Url, ViewContext ViewContext)
        CreateHtmlForRouteCulture(
            IServiceProvider services,
            string path,
            string culture)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost" + path));
        request.SetupGet(r => r.Path).Returns(path);
        request.SetupGet(r => r.RawUrl).Returns(path);
        request.SetupGet(r => r.AppRelativeCurrentExecutionFilePath)
            .Returns("~" + path);
        request.SetupGet(r => r.PathInfo).Returns(string.Empty);

        var response = new Mock<HttpResponseBase>();
        response
            .Setup(r => r.ApplyAppPathModifier(It.IsAny<string>()))
            .Returns((string value) => value);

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

        var routeData = new RouteData();
        routeData.Values["culture"] = culture;
        routeData.Values["controller"] = "Books";
        routeData.Values["action"] = "Index";
        var requestContext = new RequestContext(httpContext.Object, routeData);
        var viewData = new ViewDataDictionary();
        var viewContext = new ViewContext
        {
            RequestContext = requestContext,
            HttpContext = httpContext.Object,
            RouteData = routeData,
            ViewData = viewData,
            Writer = new StringWriter()
        };
        var html = new HtmlHelper(viewContext, new TestViewDataContainer(viewData));
        var url = AbpCultureUrlHelper.Wrap(
            new UrlHelper(requestContext, RouteTable.Routes),
            requestContext,
            httpContext.Object
        );
        return (html, url, viewContext);
    }

    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private sealed class TestWebViewPage : AbpWebViewPage
    {
        public override void Execute()
        {
        }
    }

    private sealed class TestTypedWebViewPage : AbpWebViewPage<TestModel>
    {
        public override void Execute()
        {
        }
    }

    private sealed class TestModel
    {
    }

    private sealed class LocalizationMenuContributor : IMenuContributor
    {
        public Task ConfigureMenuAsync(MenuConfigurationContext context)
        {
            if (context.Menu.Name == StandardMenus.Main)
            {
                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.Menu.Home", "Home", "~/Home")
                );
                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.Menu.Books", "Books", "/Books")
                );
                context.Menu.AddItem(
                    new ApplicationMenuItem("Test.Menu.Users", "Users", "~/Admin/Users")
                );
                context.Menu.AddItem(
                    new ApplicationMenuItem(
                        "Test.Menu.External",
                        "External",
                        "https://example.com/docs"
                    )
                );
            }

            return Task.CompletedTask;
        }
    }
}
