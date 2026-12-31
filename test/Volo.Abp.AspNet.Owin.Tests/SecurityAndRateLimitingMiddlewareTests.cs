using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Security;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class SecurityAndRateLimitingMiddlewareTests
{
    [Fact]
    public async Task Security_Headers_Should_Be_Applied()
    {
        var called = false;
        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                called = true;
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(path: "/test");
        await host.InvokeAsync(context);

        Assert.True(called);
        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"]);
        Assert.Equal("SAMEORIGIN", context.Response.Headers["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", context.Response.Headers["Referrer-Policy"]);
        Assert.Equal("camera=(), microphone=(), geolocation=()", context.Response.Headers["Permissions-Policy"]);
        Assert.Equal("frame-ancestors 'self'", context.Response.Headers["Content-Security-Policy"]);
    }

    [Fact]
    public async Task Https_Redirection_Should_Return_307_Before_Next()
    {
        var called = false;
        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetSecurityOptions>(options =>
            {
                options.EnableHttpsRedirection = true;
                options.HttpsPort = 8443;
            }),
            configurePipeline: app => app.Run(context =>
            {
                called = true;
                return Task.CompletedTask;
            })
        );

        var context = OwinTestHelper.CreateContext(method: "POST", path: "/test");
        await host.InvokeAsync(context);

        Assert.False(called);
        Assert.Equal(307, context.Response.StatusCode);
        Assert.Equal("https://localhost:8443/test", context.Response.Headers["Location"]);
    }

    [Fact]
    public async Task Hsts_Should_Only_Be_Added_For_Https_Requests()
    {
        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpAspNetSecurityOptions>(options =>
            {
                options.EnableHsts = true;
                options.HstsMaxAgeSeconds = 1234;
            })
        );

        var https = OwinTestHelper.CreateContext(scheme: "https", path: "/test");
        await host.InvokeAsync(https);
        Assert.Equal("max-age=1234; includeSubDomains", https.Response.Headers["Strict-Transport-Security"]);

        var http = OwinTestHelper.CreateContext(scheme: "http", path: "/test");
        await host.InvokeAsync(http);
        Assert.False(http.Response.Headers.ContainsKey("Strict-Transport-Security"));
    }

    [Fact]
    public async Task Rate_Limiting_Should_Return_429_After_Permit_Limit()
    {
        var called = 0;
        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpRateLimitingOptions>(options =>
            {
                options.IsEnabled = true;
                options.PermitLimit = 2;
                options.Window = TimeSpan.FromMinutes(1);
            }),
            configurePipeline: app => app.Run(context =>
            {
                called++;
                return Task.CompletedTask;
            })
        );

        var first = OwinTestHelper.CreateContext(path: "/api/test");
        await host.InvokeAsync(first);
        Assert.Equal(200, first.Response.StatusCode);
        Assert.Equal("2", first.Response.Headers["X-RateLimit-Limit"]);
        Assert.Equal("1", first.Response.Headers["X-RateLimit-Remaining"]);

        var second = OwinTestHelper.CreateContext(path: "/api/test");
        await host.InvokeAsync(second);
        Assert.Equal(200, second.Response.StatusCode);
        Assert.Equal("0", second.Response.Headers["X-RateLimit-Remaining"]);

        var third = OwinTestHelper.CreateContext(path: "/api/test");
        await host.InvokeAsync(third);
        Assert.Equal(429, third.Response.StatusCode);
        Assert.True(third.Response.Headers.ContainsKey("Retry-After"));
        Assert.Equal(2, called);
    }

    [Fact]
    public async Task Rule_With_OnlyUnsafeMethods_Should_Not_Count_Get_Requests()
    {
        var called = 0;
        using var host = OwinTestHost.Create(
            configureServices: services => services.Configure<AbpRateLimitingOptions>(options =>
            {
                options.IsEnabled = true;
                options.PermitLimit = 100;
                options.Rules.Add(new AbpRateLimitingRule
                {
                    Name = "auth",
                    PathPrefix = "/Account/",
                    PermitLimit = 1,
                    Window = TimeSpan.FromMinutes(1),
                    OnlyUnsafeMethods = true
                });
            }),
            configurePipeline: app => app.Run(context =>
            {
                called++;
                return Task.CompletedTask;
            })
        );

        for (var i = 0; i < 5; i++)
        {
            var get = OwinTestHelper.CreateContext(method: "GET", path: "/Account/Login");
            await host.InvokeAsync(get);
            Assert.Equal(200, get.Response.StatusCode);
        }

        var firstPost = OwinTestHelper.CreateContext(method: "POST", path: "/Account/Login");
        await host.InvokeAsync(firstPost);
        Assert.Equal(200, firstPost.Response.StatusCode);

        var secondPost = OwinTestHelper.CreateContext(method: "POST", path: "/Account/Login");
        await host.InvokeAsync(secondPost);
        Assert.Equal(429, secondPost.Response.StatusCode);
        Assert.Equal(6, called);
    }
}
