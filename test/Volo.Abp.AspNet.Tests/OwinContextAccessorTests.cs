using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class OwinContextAccessorTests
{
    [Fact]
    public void Context_Should_Be_Null_When_No_Request_Is_Active()
    {
        HttpContext.Current = null;

        var accessor = new OwinContextAccessor();

        Assert.Null(accessor.Context);
    }

    [Fact]
    public void Change_Should_Set_And_Restore_The_Current_Context()
    {
        HttpContext.Current = null;

        var accessor = new OwinContextAccessor();
        var first = OwinTestHelper.CreateContext();
        var second = OwinTestHelper.CreateContext();

        Assert.Null(accessor.Context);

        using (accessor.Change(first))
        {
            Assert.Same(first, accessor.Context);

            using (accessor.Change(second))
            {
                Assert.Same(second, accessor.Context);
            }

            Assert.Same(first, accessor.Context);
        }

        Assert.Null(accessor.Context);
    }

    [Fact]
    public async Task Context_Should_Flow_Across_Await()
    {
        HttpContext.Current = null;

        var accessor = new OwinContextAccessor();
        var context = OwinTestHelper.CreateContext();

        using (accessor.Change(context))
        {
            await Task.Yield();
            Assert.Same(context, accessor.Context);

            await Task.Run(() => Assert.Same(context, accessor.Context));
        }

        Assert.Null(accessor.Context);
    }

    [Fact]
    public void Context_Should_Fall_Back_To_Owin_Environment_In_HttpContext_Items()
    {
        var environment = new Dictionary<string, object>();
        var httpContext = new HttpContext(
            new HttpRequest("", "http://localhost/test", ""),
            new HttpResponse(new StringWriter())
        );
        httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] = environment;

        var previous = HttpContext.Current;
        HttpContext.Current = httpContext;

        try
        {
            var accessor = new OwinContextAccessor();
            var context = accessor.Context;

            Assert.NotNull(context);
            context!.Set("test.key", "test-value");
            Assert.Equal("test-value", environment["test.key"]);
        }
        finally
        {
            HttpContext.Current = previous;
        }
    }

    [Fact]
    public void Client_Scope_Service_Provider_Should_Be_Read_From_Owin_Environment()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var scopeAccessor = app.ServiceProvider.GetRequiredService<IClientScopeServiceProviderAccessor>();

        Assert.Throws<AbpException>(() => _ = scopeAccessor.ServiceProvider);

        var owinContext = OwinTestHelper.CreateContext();

        using (contextAccessor.Change(owinContext))
        {
            Assert.Throws<AbpException>(() => _ = scopeAccessor.ServiceProvider);

            using var scope = app.ServiceProvider.CreateScope();
            owinContext.Set(AbpAspNetConsts.RequestServicesKey, scope.ServiceProvider);

            Assert.Same(scope.ServiceProvider, scopeAccessor.ServiceProvider);
        }
    }
}
