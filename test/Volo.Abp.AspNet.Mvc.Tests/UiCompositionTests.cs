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
using Moq;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.AspNet.Mvc.UI.LayoutHooks;
using Volo.Abp.AspNet.Mvc.UI.Navigation;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Mvc.UI.Theming;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Ui.Branding;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class UiCompositionTests
{
    private sealed class TestViewDataContainer : IViewDataContainer
    {
        public TestViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private sealed class FakeViewRenderer : IViewRenderer
    {
        public List<string> RenderedPartials { get; } = new List<string>();

        public IHtmlString RenderPartial(ViewContext viewContext, string viewName, object? model = null)
        {
            return RenderPartialCore(viewName, model);
        }

        public IHtmlString RenderPartial(ControllerContext controllerContext, string viewName, object? model = null)
        {
            return RenderPartialCore(viewName, model);
        }

        public IHtmlString RenderAction(
            ViewContext viewContext,
            string actionName,
            string controllerName,
            RouteValueDictionary? routeValues = null)
        {
            return new HtmlString("<action:" + controllerName + "." + actionName + ">");
        }

        private IHtmlString RenderPartialCore(string viewName, object? model)
        {
            RenderedPartials.Add(viewName);
            return new HtmlString("<partial:" + viewName + ":" + model + ">");
        }
    }

    private sealed class TestBrandingProvider : DefaultBrandingProvider
    {
        public override string AppName => "Book Store";

        public override string LogoUrl => "~/logo.png";

        public override string LogoReverseUrl => "~/logo-dark.png";
    }

    private sealed class OtherTheme : ThemeBase
    {
        public override string Name => "other";

        public override string GetLayoutPath(string layoutName)
        {
            return "~/Views/Themes/Other/" + layoutName + ".cshtml";
        }
    }

    private sealed class FakeToolbarViewItem : IAbpViewItemRenderer
    {
        public Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context)
        {
            return Task.FromResult<IHtmlString>(new HtmlString("component-toolbar-item"));
        }
    }

    private sealed class TestToolbarContributor : IToolbarContributor
    {
        public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
        {
            if (context.Toolbar.Name != StandardToolbars.Main)
            {
                return Task.CompletedTask;
            }

            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Late.cshtml", "late")
                {
                    Order = 20
                }
            );
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Early.cshtml", "early")
                {
                    Order = 10
                }.RequirePermissions("Allowed.Permission")
            );
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Partial/Hidden.cshtml")
                {
                    Order = 5
                }.RequirePermissions("Missing.Permission")
            );
            context.Toolbar.Items.Add(
                new ToolbarItem(typeof(FakeToolbarViewItem))
                {
                    Order = 30
                }
            );
            return Task.CompletedTask;
        }
    }

    private sealed class TestLayoutHookContributor
    {
    }

    private static (HtmlHelper Html, UrlHelper Url, ViewContext ViewContext) CreateHtml(
        IServiceProvider services)
    {
        var request = new Mock<HttpRequestBase>();
        request.SetupGet(r => r.ApplicationPath).Returns("/");
        request.SetupGet(r => r.Url).Returns(new Uri("http://localhost/"));
        request.SetupGet(r => r.Path).Returns("/");
        request.SetupGet(r => r.RawUrl).Returns("/");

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
            new UrlHelper(requestContext, new RouteCollection()),
            viewContext
        );
    }

    [Fact]
    public void ThemeManager_Should_Resolve_Default_And_Custom_Themes()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
            services.Configure<AbpThemingOptions>(options =>
            {
                options.DefaultThemeName = AdminLteTheme.ThemeName;
                options.AddTheme(new BasicTheme());
                options.AddTheme(new AdminLteTheme());
            })
        );
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IThemeManager>();

        Assert.Equal("adminlte", manager.CurrentTheme.Name);
        Assert.Equal(
            "~/Views/Themes/AdminLte/Application.cshtml",
            manager.CurrentTheme.GetLayoutPath(StandardLayouts.Application)
        );
        Assert.True(manager.TryGetTheme("basic", out var basicTheme));
        Assert.Equal(
            "~/Views/Themes/Basic/Account.cshtml",
            basicTheme!.GetLayoutPath(StandardLayouts.Account)
        );
        Assert.Throws<Volo.Abp.AbpException>(() => manager.GetTheme("missing"));
    }

    [Fact]
    public void Html_GetThemeLayout_Should_Resolve_Layout_From_Current_Theme()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpThemingOptions>(options =>
            {
                options.DefaultThemeName = "other";
                options.AddTheme(new OtherTheme());
            });
            services.Replace(
                ServiceDescriptor.Singleton<IThemeSelector, FixedThemeSelector>()
            );
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var (html, _, _) = CreateHtml(scope.ServiceProvider);

        Assert.Equal(
            "~/Views/Themes/Other/Empty.cshtml",
            html.GetThemeLayout(StandardLayouts.Empty)
        );
        Assert.Equal("other", html.GetCurrentTheme().Name);
    }

    [Fact]
    public void Branding_Should_Use_Replaced_Provider_And_Resolve_Urls()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Replace(
                ServiceDescriptor.Singleton<IBrandingProvider, TestBrandingProvider>()
            );
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var (html, url, _) = CreateHtml(scope.ServiceProvider);

        var branding = html.GetBranding();
        Assert.Equal("Book Store", branding.AppName);
        Assert.Equal("/logo.png", url.ResolveBrandingUrl(branding.LogoUrl));
        Assert.Equal("/logo.png", url.ResolveBrandingUrl("logo.png"));
        Assert.Equal("/logo.png", url.ResolveBrandingUrl("/logo.png"));
        Assert.Equal(
            "https://cdn.example.com/logo.png",
            url.ResolveBrandingUrl("https://cdn.example.com/logo.png")
        );
        Assert.Equal("/it\\'s.png", url.ResolveBrandingCssUrl("~/it's.png"));
    }

    [Fact]
    public void PageLayout_Should_Be_Scoped_And_Render_Title_And_Breadcrumb()
    {
        using var host = MvcTestOwinHost.Create();
        using var scope1 = host.Bootstrapper.ServiceProvider.CreateScope();
        using var scope2 = host.Bootstrapper.ServiceProvider.CreateScope();

        var layout1 = scope1.ServiceProvider.GetRequiredService<IPageLayout>();
        var layout1Again = scope1.ServiceProvider.GetRequiredService<IPageLayout>();
        var layout2 = scope2.ServiceProvider.GetRequiredService<IPageLayout>();

        Assert.Same(layout1, layout1Again);
        Assert.NotSame(layout1, layout2);

        layout1.Content.Title = "Books";
        layout1.Content.BreadCrumb.Add("Library", "/", "fa fa-book");

        var (html, _, _) = CreateHtml(scope1.ServiceProvider);
        Assert.Equal("Books", html.GetPageLayoutTitle("Fallback"));
        Assert.Equal(layout1, html.GetPageLayout());

        var breadcrumb = html.AbpPageBreadcrumb().ToHtmlString();
        Assert.Contains("aria-label=\"breadcrumb\"", breadcrumb);
        Assert.Contains("href=\"/\"", breadcrumb);
        Assert.Contains("fa fa-book", breadcrumb);
        Assert.Contains("Library", breadcrumb);
        Assert.Contains("Books", breadcrumb);
        Assert.Contains("active", breadcrumb);

        var (emptyHtml, _, _) = CreateHtml(scope2.ServiceProvider);
        Assert.Equal("Fallback", emptyHtml.GetPageLayoutTitle("Fallback"));
        Assert.Equal(string.Empty, emptyHtml.AbpPageBreadcrumb().ToHtmlString());
    }

    [Fact]
    public void Navigation_MenuActive_Should_Honor_PageLayout_MenuItemName()
    {
        using var host = MvcTestOwinHost.Create();
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var pageLayout = scope.ServiceProvider.GetRequiredService<IPageLayout>();
        pageLayout.Content.MenuItemName = "Test.Books";

        var (html, _, _) = CreateHtml(scope.ServiceProvider);
        var item = new ApplicationMenuItem("Test.Books", "Books", "/books");

        Assert.True(html.IsMenuActive(item));
        Assert.False(html.IsMenuActive(new ApplicationMenuItem("Test.Authors", "Authors", "/authors")));
    }

    [Fact]
    public async Task ToolbarManager_Should_Order_And_Filter_Items_By_Permissions()
    {
        var renderer = new FakeViewRenderer();
        var checker = new FakePermissionChecker("Allowed.Permission");
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpToolbarOptions>(options =>
            {
                options.Contributors.Add(new TestToolbarContributor());
            });
            services.Replace(ServiceDescriptor.Singleton<IViewRenderer>(renderer));
            services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(checker));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IToolbarManager>();

        var toolbar = await manager.GetToolbarAsync(StandardToolbars.Main);

        Assert.Equal(3, toolbar.Items.Count);
        Assert.Equal("~/Views/Partial/Early.cshtml", toolbar.Items[0].PartialViewName);
        Assert.Equal("~/Views/Partial/Late.cshtml", toolbar.Items[1].PartialViewName);
        Assert.Equal(typeof(FakeToolbarViewItem), toolbar.Items[2].ComponentType);
        Assert.DoesNotContain(toolbar.Items, item => item.PartialViewName == "~/Views/Partial/Hidden.cshtml");
        Assert.Contains("Allowed.Permission", checker.CheckedPermissions);
    }

    [Fact]
    public void Html_AbpToolbar_Should_Render_Items_Through_ViewRenderer()
    {
        var renderer = new FakeViewRenderer();
        var checker = new FakePermissionChecker("Allowed.Permission");
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpToolbarOptions>(options =>
            {
                options.Contributors.Add(new TestToolbarContributor());
            });
            services.Replace(ServiceDescriptor.Singleton<IViewRenderer>(renderer));
            services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(checker));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var (html, _, _) = CreateHtml(scope.ServiceProvider);

        var output = html.AbpToolbar(StandardToolbars.Main).ToHtmlString();

        Assert.Contains("<partial:~/Views/Partial/Early.cshtml:early>", output);
        Assert.Contains("<partial:~/Views/Partial/Late.cshtml:late>", output);
        Assert.Contains("component-toolbar-item", output);
        Assert.DoesNotContain("Hidden", output);
        Assert.Equal(
            new[]
            {
                "~/Views/Partial/Early.cshtml",
                "~/Views/Partial/Late.cshtml"
            },
            renderer.RenderedPartials.ToArray()
        );
    }

    [Fact]
    public void LayoutHooks_Should_Filter_By_Layout_Order_And_Render_Items()
    {
        var renderer = new FakeViewRenderer();
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpLayoutHookOptions>(options =>
            {
                options.Add(
                    LayoutHooks.Head.Last,
                    "~/Views/Hooks/All.cshtml",
                    model: "all",
                    order: 20
                );
                options.Add(
                    LayoutHooks.Head.Last,
                    "~/Views/Hooks/Application.cshtml",
                    layout: StandardLayouts.Application,
                    model: "app",
                    order: 10
                );
                options.Add(
                    LayoutHooks.Head.Last,
                    typeof(FakeToolbarViewItem),
                    order: 15
                );
                options.Add(
                    LayoutHooks.Head.Last,
                    "~/Views/Hooks/Account.cshtml",
                    layout: StandardLayouts.Account,
                    model: "account",
                    order: 5
                );
            });
            services.Replace(ServiceDescriptor.Singleton<IViewRenderer>(renderer));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<ILayoutHookManager>();

        var items = manager.GetItems(LayoutHooks.Head.Last, StandardLayouts.Application);
        Assert.Equal(
            new[]
            {
                "~/Views/Hooks/Application.cshtml",
                null,
                "~/Views/Hooks/All.cshtml"
            },
            items.Select(item => item.PartialViewName).ToArray()
        );

        var (html, _, _) = CreateHtml(scope.ServiceProvider);
        var output = html.AbpLayoutHook(
            LayoutHooks.Head.Last,
            StandardLayouts.Application
        ).ToHtmlString();

        Assert.Contains("<partial:~/Views/Hooks/Application.cshtml:app>", output);
        Assert.Contains("component-toolbar-item", output);
        Assert.Contains("<partial:~/Views/Hooks/All.cshtml:all>", output);
        Assert.DoesNotContain("Account", output);
    }

    [Fact]
    public async Task ToolbarManager_Should_Support_RequireAny_Permissions()
    {
        var checker = new FakePermissionChecker("Allowed.Permission");
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AbpToolbarOptions>(options =>
            {
                options.Contributors.Add(new RequireAnyContributor());
            });
            services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(checker));
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<IToolbarManager>();

        var toolbar = await manager.GetToolbarAsync(StandardToolbars.Main);

        Assert.Single(toolbar.Items);
        Assert.Equal("~/Views/Partial/Any.cshtml", toolbar.Items[0].PartialViewName);
    }

    private sealed class RequireAnyContributor : IToolbarContributor
    {
        public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
        {
            if (context.Toolbar.Name == StandardToolbars.Main)
            {
                context.Toolbar.Items.Add(
                    new ToolbarItem("~/Views/Partial/Any.cshtml")
                    {
                        Order = 1
                    }.RequirePermissions(
                        requireAll: false,
                        "Allowed.Permission",
                        "Missing.Permission"
                    )
                );
                context.Toolbar.Items.Add(
                    new ToolbarItem("~/Views/Partial/All.cshtml")
                    {
                        Order = 2
                    }.RequirePermissions(
                        requireAll: true,
                        "Allowed.Permission",
                        "Missing.Permission"
                    )
                );
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FixedThemeSelector : IThemeSelector
    {
        public ITheme SelectTheme(ThemeSelectionContext context)
        {
            return new OtherTheme();
        }
    }
}
