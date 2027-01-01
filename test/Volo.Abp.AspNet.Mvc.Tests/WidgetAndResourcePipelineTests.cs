using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.AspNet.Mvc.UI.Widgets;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.Users;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public sealed class WidgetStyleContributor : BundleContributor
{
    public override void ConfigureBundle(BundleConfigurationContext context)
    {
        context.Files.Add(new BundleFile("~/Content/widget-contributor.css"));
    }
}

public sealed class WidgetScriptContributor : BundleContributor
{
    public override void ConfigureBundle(BundleConfigurationContext context)
    {
        context.Files.Add(new BundleFile("~/Content/widget-contributor.js"));
    }
}

[Widget(
    DisplayName = "Decorated widget",
    StyleTypes = new[] { typeof(WidgetStyleContributor) },
    StyleFiles = new[] { "~/Content/widget.css" },
    ScriptTypes = new[] { typeof(WidgetScriptContributor) },
    ScriptFiles = new[] { "~/Content/widget.js" },
    RefreshUrl = "~/Widgets/Refresh",
    AutoInitialize = true
)]
public sealed class DecoratedWidget : IAbpViewItemRenderer
{
    public Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context)
    {
        return Task.FromResult<IHtmlString>(
            new HtmlString("<span class=\"decorated-widget\">" + context.Model + "</span>")
        );
    }
}

[Widget]
public sealed class PartialOnlyWidget
{
}

[Widget(RequiredPolicies = new[] { "Missing.Permission" })]
public sealed class DeniedWidget
{
}

[Widget(RequiredPolicies = new[] { "Allowed.Permission" })]
public sealed class PermissionWidget
{
}

[Widget(RequiresAuthentication = true)]
public sealed class AuthenticationWidget
{
}

[Widget]
public sealed class AutoRegisteredWidget : AbpWidget
{
    public override Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context)
    {
        return Task.FromResult<IHtmlString>(new HtmlString("auto-widget"));
    }
}

public sealed class PlainComponent
{
}

public class WidgetAndResourcePipelineTests
{
    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private sealed class RecordingViewRenderer : IViewRenderer
    {
        public List<(string ViewName, object? Model)> Partials { get; } =
            new List<(string ViewName, object? Model)>();

        public IHtmlString RenderPartial(ViewContext viewContext, string viewName, object? model = null)
        {
            Partials.Add((viewName, model));
            return new HtmlString("<partial:" + viewName + ":" + model + ">");
        }

        public IHtmlString RenderPartial(ControllerContext controllerContext, string viewName, object? model = null)
        {
            Partials.Add((viewName, model));
            return new HtmlString("<partial:" + viewName + ":" + model + ">");
        }

        public IHtmlString RenderAction(
            ViewContext viewContext,
            string actionName,
            string controllerName,
            RouteValueDictionary? routeValues = null)
        {
            return new HtmlString("<action>");
        }
    }

    [Fact]
    public void WidgetDefinition_Should_Parse_Attribute_Metadata_And_Resources()
    {
        var definition = new WidgetDefinition(typeof(DecoratedWidget));

        Assert.Equal("Decorated", definition.Name);
        Assert.Equal(typeof(DecoratedWidget), definition.ViewComponentType);
        Assert.Equal(typeof(DecoratedWidget), definition.WidgetType);
        Assert.Equal("Decorated widget", Assert.IsType<FixedLocalizableString>(definition.DisplayName).Value);
        Assert.False(definition.RequiresAuthentication);
        Assert.Empty(definition.RequiredPolicies);
        Assert.Equal("~/Widgets/Refresh", definition.RefreshUrl);
        Assert.True(definition.AutoInitialize);

        Assert.Equal(2, definition.Styles.Count);
        Assert.Equal(typeof(WidgetStyleContributor), definition.Styles[0].Type);
        Assert.Null(definition.Styles[0].Src);
        Assert.Equal("~/Content/widget.css", definition.Styles[1].Src);
        Assert.Null(definition.Styles[1].Type);

        Assert.Equal(2, definition.Scripts.Count);
        Assert.Equal(typeof(WidgetScriptContributor), definition.Scripts[0].Type);
        Assert.Equal("~/Content/widget.js", definition.Scripts[1].Src);

        Assert.True(WidgetAttribute.IsWidget(typeof(DecoratedWidget)));
        Assert.False(WidgetAttribute.IsWidget(typeof(PlainComponent)));
        Assert.Throws<AbpException>(() => WidgetAttribute.Get(typeof(PlainComponent)));
    }

    [Fact]
    public void WidgetDefinition_Should_Support_Fluent_Configuration_And_Type_Registration()
    {
        var definition = new WidgetDefinition(typeof(PartialOnlyWidget));
        Assert.Equal("PartialOnly", definition.Name);

        definition
            .WithStyles("~/extra.css")
            .WithStyles(typeof(WidgetStyleContributor))
            .WithScripts("~/extra.js")
            .WithScripts(typeof(WidgetScriptContributor))
            .WithRequiredPolicies("P1")
            .WithRequiresAuthentication()
            .WithRefreshUrl("/refresh")
            .WithAutoInitialize();

        Assert.Equal(2, definition.Styles.Count);
        Assert.Equal("~/extra.css", definition.Styles[0].Src);
        Assert.Equal(typeof(WidgetStyleContributor), definition.Styles[1].Type);
        Assert.Equal(2, definition.Scripts.Count);
        Assert.Equal("~/extra.js", definition.Scripts[0].Src);
        Assert.Equal(typeof(WidgetScriptContributor), definition.Scripts[1].Type);
        Assert.Equal(new[] { "P1" }, definition.RequiredPolicies);
        Assert.True(definition.RequiresAuthentication);
        Assert.Equal("/refresh", definition.RefreshUrl);
        Assert.True(definition.AutoInitialize);

        var collection = new WidgetDefinitionCollection();
        collection.Add(definition);
        collection.Add(typeof(DecoratedWidget));

        Assert.Same(definition, collection.Find("PartialOnly"));
        Assert.Same(definition, collection.Find("partialonly"));
        Assert.Same(definition, collection.Find<PartialOnlyWidget>());
        Assert.NotNull(collection.Find("Decorated"));
        Assert.Equal(2, collection.GetAll().Count);
    }

    [Fact]
    public void Auto_Registered_Widgets_Should_Be_Added_To_Widget_Options()
    {
        using var host = MvcTestOwinHost.Create();

        var options = host.Bootstrapper.ServiceProvider
            .GetRequiredService<IOptions<AbpWidgetOptions>>()
            .Value;

        var widget = options.Widgets.Find<AutoRegisteredWidget>();
        Assert.NotNull(widget);
        Assert.Equal("AutoRegistered", widget!.Name);
        Assert.NotNull(host.Bootstrapper.ServiceProvider.GetService<AutoRegisteredWidget>());
    }

    [Fact]
    public async Task WidgetManager_Should_Check_Permissions_And_Authentication()
    {
        var isAuthenticated = false;
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(() => isAuthenticated);

        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpWidgetOptions>(options =>
            {
                options.Widgets.Add(typeof(PermissionWidget));
                options.Widgets.Add(typeof(AuthenticationWidget));
            });
            services.Replace(
                ServiceDescriptor.Singleton<IPermissionChecker>(
                    new FakePermissionChecker("Allowed.Permission")
                )
            );
            services.Replace(
                ServiceDescriptor.Scoped<ICurrentUser>(_ => currentUser.Object)
            );
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IWidgetManager>();

        Assert.True(await manager.IsGrantedAsync(typeof(PermissionWidget)));
        Assert.True(await manager.IsGrantedAsync("Permission"));

        Assert.False(await manager.IsGrantedAsync(typeof(AuthenticationWidget)));
        isAuthenticated = true;
        Assert.True(await manager.IsGrantedAsync("Authentication"));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => manager.IsGrantedAsync(typeof(DeniedWidget))
        );
    }

    [Fact]
    public void PageWidgetManager_Should_Be_Scoped_And_Deduplicate_Widgets()
    {
        using var host = MvcTestOwinHost.Create();
        using var scope1 = host.Bootstrapper.ServiceProvider.CreateScope();
        using var scope2 = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager1 = scope1.ServiceProvider.GetRequiredService<IPageWidgetManager>();
        var manager2 = scope2.ServiceProvider.GetRequiredService<IPageWidgetManager>();
        var widget = new WidgetDefinition(typeof(PartialOnlyWidget));

        Assert.NotSame(manager1, manager2);
        Assert.True(manager1.TryAdd(widget));
        Assert.False(manager1.TryAdd(widget));
        Assert.False(manager1.TryAdd(new WidgetDefinition(typeof(PartialOnlyWidget))));
        Assert.Single(manager1.GetAll());
        Assert.Empty(manager2.GetAll());
    }

    [Fact]
    public void RenderWidget_Should_Wrap_Content_Register_Widget_And_Render_Resources()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
            },
            files: new Dictionary<string, string>
            {
                ["Content/widget.css"] = ".widget {}",
                ["Content/widget.js"] = "var widget = 1;",
                ["Content/widget-contributor.css"] = ".contributor {}",
                ["Content/widget-contributor.js"] = "var contributor = 1;"
            },
            configureServices: services =>
            {
                services.Replace(
                    ServiceDescriptor.Singleton<IPermissionChecker>(
                        new FakePermissionChecker("Allowed.Permission")
                    )
                );
            }
        );
        using var scope = environment.CreateScope();
        var html = CreateHtml(scope.ServiceProvider).Html;

        Assert.Equal(string.Empty, html.AbpWidgetStyles().ToHtmlString());
        Assert.Equal(string.Empty, html.AbpWidgetScripts().ToHtmlString());

        var rendered = html.RenderWidget<DecoratedWidget>("Shelf").ToHtmlString();
        Assert.StartsWith(
            "<div class=\"abp-widget-wrapper\" data-widget-name=\"Decorated\" data-refresh-url=\"/Widgets/Refresh\" data-widget-auto-init=\"true\">",
            rendered
        );
        Assert.Contains("<span class=\"decorated-widget\">Shelf</span>", rendered);
        Assert.EndsWith("</div>", rendered);

        var pageWidgets = scope.ServiceProvider.GetRequiredService<IPageWidgetManager>();
        Assert.Single(pageWidgets.GetAll());
        Assert.Equal("Decorated", pageWidgets.GetAll()[0].Name);

        var styles = html.AbpWidgetStyles().ToHtmlString();
        Assert.Contains("href=\"/Content/widget-contributor.css\"", styles);
        Assert.Contains("href=\"/Content/widget.css\"", styles);
        Assert.Contains("rel=\"stylesheet\"", styles);

        var scripts = html.AbpWidgetScripts().ToHtmlString();
        Assert.Contains("src=\"/Content/widget-contributor.js\"", scripts);
        Assert.Contains("src=\"/Content/widget.js\"", scripts);

        Assert.Equal(
            string.Empty,
            html.RenderWidget<DeniedWidget>().ToHtmlString()
        );
        Assert.Single(pageWidgets.GetAll());
    }

    [Fact]
    public void RenderWidget_Should_Use_Convention_View_For_Partial_Widgets_And_Fall_Back_For_Components()
    {
        var renderer = new RecordingViewRenderer();
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpWidgetOptions>(options =>
            {
                options.Widgets.Add(typeof(PartialOnlyWidget));
            });
            services.Replace(ServiceDescriptor.Singleton<IViewRenderer>(renderer));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var html = CreateHtml(scope.ServiceProvider).Html;

        var partialWidget = html.RenderWidget<PartialOnlyWidget>("data").ToHtmlString();
        Assert.Contains("data-widget-name=\"PartialOnly\"", partialWidget);
        Assert.Contains(
            "<partial:~/Views/Shared/Components/PartialOnly/Default.cshtml:data>",
            partialWidget
        );

        var plainComponent = html.RenderWidget<PlainComponent>("plain").ToHtmlString();
        Assert.DoesNotContain("abp-widget-wrapper", plainComponent);
        Assert.Equal(
            "<partial:~/Views/Shared/Components/PlainComponent/Default.cshtml:plain>",
            plainComponent
        );
        Assert.Equal(2, renderer.Partials.Count);
        Assert.Equal(
            "~/Views/Shared/Components/PartialOnly/Default.cshtml",
            renderer.Partials[0].ViewName
        );
    }

    [Fact]
    public void WebRequestResources_Should_Deduplicate_Resources_Per_Request_Path()
    {
        var accessor = new OwinContextAccessor();
        using var ambient = accessor.Change(OwinTestHelper.CreateContext(path: "/Books"));
        var resources = new WebRequestResources(accessor);

        var first = resources.TryAdd(new List<BundleFile>
        {
            new BundleFile("~/Content/a.css"),
            new BundleFile("~/Content/b.css")
        });
        Assert.Equal(2, first.Count);

        var second = resources.TryAdd(new List<BundleFile>
        {
            new BundleFile("~/Content/b.css"),
            new BundleFile("~/Content/c.css")
        });
        Assert.Single(second);
        Assert.Equal("~/Content/c.css", second[0].FileName);

        var third = resources.TryAdd(new List<BundleFile>
        {
            new BundleFile("~/Content/a.css"),
            new BundleFile("~/Content/c.css")
        });
        Assert.Empty(third);
    }

    [Fact]
    public void WebRequestResources_Should_Not_Deduplicate_Outside_An_Http_Request()
    {
        var resources = new WebRequestResources(new OwinContextAccessor());
        var input = new List<BundleFile> { new BundleFile("~/Content/a.css") };

        Assert.Single(resources.TryAdd(input));
        Assert.Single(resources.TryAdd(input));
    }

    [Fact]
    public async Task BundleManager_Should_Deduplicate_Resources_Across_Bundles_Within_A_Request()
    {
        using var environment = new BundlingTestEnvironment(
            configureOptions: options =>
            {
                options.Mode = BundlingMode.None;
                options.ScriptBundles.Add("First", bundle => bundle.AddFiles(
                    "~/Content/a.js",
                    "~/Content/shared.js"
                ));
                options.ScriptBundles.Add("Second", bundle => bundle.AddFiles(
                    "~/Content/shared.js",
                    "~/Content/b.js"
                ));
            }
        );
        using var scope = environment.CreateScope();
        var accessor = environment.Services.GetRequiredService<IOwinContextAccessor>();
        using var ambient = accessor.Change(OwinTestHelper.CreateContext(path: "/Page"));

        var manager = scope.ServiceProvider.GetRequiredService<IBundleManager>();
        var first = await manager.GetScriptBundleFilesAsync("First");
        var second = await manager.GetScriptBundleFilesAsync("Second");

        Assert.Equal(
            new[] { "~/Content/a.js", "~/Content/shared.js" },
            first.Select(file => file.FileName).ToArray()
        );
        Assert.Equal(
            new[] { "~/Content/b.js" },
            second.Select(file => file.FileName).ToArray()
        );
    }

    private static (HtmlHelper Html, UrlHelper Url) CreateHtml(IServiceProvider services)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/Home"));
        request.SetupGet(r => r.Path).Returns("/Home");
        request.SetupGet(r => r.RawUrl).Returns("/Home");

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

        var routeData = new RouteData();
        var requestContext = new RequestContext(httpContext.Object, routeData);
        var viewData = new ViewDataDictionary();
        var writer = new StringWriter();
        var viewContext = new ViewContext
        {
            RequestContext = requestContext,
            HttpContext = httpContext.Object,
            RouteData = routeData,
            ViewData = viewData,
            Writer = writer
        };

        return (
            new HtmlHelper(viewContext, new TestViewDataContainer(viewData)),
            new UrlHelper(requestContext, new RouteCollection())
        );
    }
}
