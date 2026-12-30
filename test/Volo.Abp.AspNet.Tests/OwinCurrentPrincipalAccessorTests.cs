using System;
using System.IO;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Security.Claims;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class OwinCurrentPrincipalAccessorTests
{
    [Fact]
    public void Should_Read_ClaimsPrincipal_From_Owin_Request()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
                new Claim(AbpClaimTypes.UserName, "alice")
            },
            "TestAuth"
        ));

        var accessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var context = OwinTestHelper.CreateContext(user: principal);

        using (accessor.Change(context))
        {
            var current = principalAccessor.Principal;
            Assert.Same(principal, current);
            Assert.True(current.Identity!.IsAuthenticated);
            Assert.Equal("alice", current.FindFirst(AbpClaimTypes.UserName)!.Value);
        }
    }

    [Fact]
    public void Should_Convert_Legacy_Principal_To_ClaimsPrincipal()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var legacyPrincipal = new GenericPrincipal(new GenericIdentity("bob", "Forms"), Array.Empty<string>());

        var accessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var context = OwinTestHelper.CreateContext(user: legacyPrincipal);

        using (accessor.Change(context))
        {
            var current = principalAccessor.Principal;

            Assert.True(current.Identity!.IsAuthenticated);
            Assert.Equal("Forms", current.Identity.AuthenticationType);
            Assert.Equal("bob", current.Identity.Name);
            Assert.Equal("bob", current.FindFirst(AbpClaimTypes.UserName)!.Value);
        }
    }

    [Fact]
    public void Change_Should_Override_Ambient_Principal_And_Restore_It()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var customPrincipal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(AbpClaimTypes.UserName, "impersonated") },
            "TestAuth"
        ));

        using (principalAccessor.Change(customPrincipal))
        {
            Assert.Same(customPrincipal, principalAccessor.Principal);
        }

        Assert.NotSame(customPrincipal, principalAccessor.Principal);
    }

    [Fact]
    public void Should_Fall_Back_To_Thread_Principal()
    {
        HttpContext.Current = null;

        var previous = Thread.CurrentPrincipal;
        Thread.CurrentPrincipal = new GenericPrincipal(new GenericIdentity("thread-user", "Forms"), Array.Empty<string>());

        try
        {
            var accessor = new OwinCurrentPrincipalAccessor(new OwinContextAccessor());
            var principal = accessor.Principal;

            Assert.Equal("thread-user", principal.Identity!.Name);
            Assert.True(principal.Identity.IsAuthenticated);
            Assert.Equal("thread-user", principal.FindFirst(AbpClaimTypes.UserName)!.Value);
        }
        finally
        {
            Thread.CurrentPrincipal = previous;
        }
    }

    [Fact]
    public void Should_Fall_Back_To_HttpContext_User()
    {
        var previousHttpContext = HttpContext.Current;
        var httpContext = new HttpContext(
            new HttpRequest("", "http://localhost/test", ""),
            new HttpResponse(new StringWriter())
        )
        {
            User = new GenericPrincipal(new GenericIdentity("web-user", "Forms"), Array.Empty<string>())
        };

        HttpContext.Current = httpContext;

        try
        {
            var accessor = new OwinCurrentPrincipalAccessor(new OwinContextAccessor());
            var principal = accessor.Principal;

            Assert.Equal("web-user", principal.Identity!.Name);
            Assert.True(principal.Identity.IsAuthenticated);
            Assert.Equal("web-user", principal.FindFirst(AbpClaimTypes.UserName)!.Value);
        }
        finally
        {
            HttpContext.Current = previousHttpContext;
        }
    }
}
