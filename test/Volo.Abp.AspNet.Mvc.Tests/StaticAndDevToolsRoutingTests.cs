using System.Web.Mvc;
using System.Web.Routing;
using Volo.Abp.AspNet.Mvc.Extensions;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class StaticAndDevToolsRoutingTests
{
    [Fact]
    public void IgnoreAbpStaticFiles_Should_Ignore_SourceMaps_And_DevTools_Paths()
    {
        var routes = new RouteCollection();
        routes.IgnoreAbpStaticFiles();
        routes.MapRoute(
            "Default",
            "{controller}/{action}/{id}",
            new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        Assert.IsType<StopRoutingHandler>(
            GetRouteHandler(routes, "/libs/moment/moment.min.js.map")
        );
        Assert.IsType<StopRoutingHandler>(
            GetRouteHandler(routes, "/.well-known/appspecific/com.chrome.devtools.json")
        );
        Assert.IsType<StopRoutingHandler>(GetRouteHandler(routes, "/devtools/page/1"));
        Assert.IsType<MvcRouteHandler>(GetRouteHandler(routes, "/Home/Index"));
    }

    [Theory]
    [InlineData("/.well-known/appspecific/com.chrome.devtools")]
    [InlineData("/devtools/page/1")]
    [InlineData("/libs/moment/moment.min.js.map")]
    [InlineData("/__bundles/Global.js.map")]
    public void NonHtml_Requests_Should_Not_Use_Html_Error_Pages(string path)
    {
        var owinContext = OwinTestHelper.CreateContext(path: path);
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);

        Assert.False(AbpMvcActionHelper.IsHtmlErrorPageRequest(httpContext));
    }

    private static IRouteHandler? GetRouteHandler(RouteCollection routes, string path)
    {
        var owinContext = OwinTestHelper.CreateContext(path: path);
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
        return routes.GetRouteData(httpContext)?.RouteHandler;
    }
}
