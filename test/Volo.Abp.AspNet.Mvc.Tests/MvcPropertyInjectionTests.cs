using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcPropertyInjectionTests
{
    [Fact]
    public void Di_Resolved_Controller_Should_Receive_LazyServiceProvider_By_Property_Injection()
    {
        using var client = MvcTestClient.Create();
        var provider = client.Host.Bootstrapper.ServiceProvider;

        using var scope = provider.CreateScope();
        var controller = scope.ServiceProvider.GetRequiredService<MvcTestController>();
        var scopedDependency = scope.ServiceProvider.GetRequiredService<ScopedTestDependency>();

        Assert.NotNull(controller.LazyServiceProvider);
        Assert.Same(
            scopedDependency,
            controller.LazyServiceProvider.LazyGetRequiredService<ScopedTestDependency>()
        );
    }

    [Fact]
    public async Task Fallback_Activated_Controller_Should_Receive_LazyServiceProvider()
    {
        using var client = MvcTestClient.Create(
            controller: "FallbackProperty",
            action: "Probe"
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            path: "/FallbackProperty/Probe"
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("injected", result.Response.BodyText);

        var controller = Assert.IsType<FallbackPropertyController>(result.Controller);
        Assert.NotNull(controller.LazyServiceProvider);
        Assert.NotNull(controller.CurrentTenantProbe);
    }

    [Fact]
    public async Task Manually_Activated_Controller_Should_Populate_LazyServiceProvider_From_Owin_Request()
    {
        FallbackPropertyController? controller = null;
        using var host = MvcTestOwinHost.Create(configurePipeline: app => app.Run(owinContext =>
        {
            var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
            var routeData = new RouteData();
            routeData.Values["controller"] = "FallbackProperty";
            routeData.Values["action"] = "Probe";

            controller = new FallbackPropertyController
            {
                TempDataProvider = new NullTempDataProvider(),
                ValidateRequest = false
            };
            ((IController)controller).Execute(new RequestContext(httpContext, routeData));
            return Task.CompletedTask;
        }));

        await host.InvokeAsync(OwinTestHelper.CreateContext(path: "/FallbackProperty/Probe"));

        Assert.NotNull(controller);
        Assert.NotNull(controller!.LazyServiceProvider);
        Assert.True(controller.CurrentTenantProbe);
    }
}

[DisableConventionalRegistration]
public class FallbackPropertyController : AbpController
{
    public bool? CurrentTenantProbe { get; private set; }

    public ContentResult Probe()
    {
        CurrentTenantProbe = CurrentTenant != null;
        return Content(LazyServiceProvider != null ? "injected" : "missing");
    }
}
