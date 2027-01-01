using System;
using System.Threading.Tasks;
using Microsoft.Owin;
using MsOptions = Microsoft.Extensions.Options.Options;
using Volo.Abp.AspNet.Security.AntiForgery;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcAntiForgeryTests
{
    [Fact]
    public async Task Post_Without_Cookies_Should_Be_Skipped_For_Non_Browser_Clients()
    {
        using var client = MvcTestClient.Create(action: "AntiForgeryPost");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Post_With_Auth_Cookie_And_No_Token_Should_Return_400()
    {
        using var client = MvcTestClient.Create(action: "AntiForgeryPost");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            configure: context => context.Request.Headers.SetValues(
                "Cookie",
                new[] { ".AspNet.ApplicationCookie=authenticated" }
            )
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Post_With_Validation_Cookie_And_No_Token_Should_Return_400()
    {
        using var client = MvcTestClient.Create(action: "AntiForgeryPost");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            configure: context => context.Request.Headers.SetValues(
                "Cookie",
                new[] { "__RequestVerificationToken=validation" }
            )
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Disabled_Attribute_Should_Skip_Validation()
    {
        using var client = MvcTestClient.Create(action: "AntiForgeryDisabledPost");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            configure: context => context.Request.Headers.SetValues(
                "Cookie",
                new[] { ".AspNet.ApplicationCookie=authenticated" }
            )
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public void Manager_Should_Set_JavaScript_Readable_Xsrf_Cookie_And_Reuse_Validation_Cookie()
    {
        var manager = new AbpAntiForgeryManager(MsOptions.Create(new AbpAntiForgeryOptions()));

        var firstOwinContext = OwinTestHelper.CreateContext();
        var firstHttpContext = MvcTestHttpContextFactory.Create(firstOwinContext, out var firstState);
        manager.SetCookie(firstHttpContext);

        var validationCookie = firstState.Cookies["__RequestVerificationToken"];
        var xsrfCookie = firstState.Cookies["XSRF-TOKEN"];
        Assert.NotNull(validationCookie);
        Assert.NotNull(xsrfCookie);
        Assert.True(validationCookie.HttpOnly);
        Assert.False(xsrfCookie.HttpOnly);
        Assert.True(AbpAntiForgeryTokenValidator.IsValid(validationCookie.Value, xsrfCookie.Value));

        var secondOwinContext = OwinTestHelper.CreateContext(
            configure: context => context.Request.Headers.SetValues(
                "Cookie",
                new[] { "__RequestVerificationToken=" + validationCookie.Value }
            )
        );
        var secondHttpContext = MvcTestHttpContextFactory.Create(secondOwinContext, out var secondState);
        manager.SetCookie(secondHttpContext);

        Assert.Null(secondState.Cookies["__RequestVerificationToken"]);
        var refreshedXsrfCookie = secondState.Cookies["XSRF-TOKEN"];
        Assert.NotNull(refreshedXsrfCookie);
        Assert.True(
            AbpAntiForgeryTokenValidator.IsValid(
                validationCookie.Value,
                refreshedXsrfCookie.Value
            )
        );
    }

    [Fact]
    public void Manager_Should_Respect_Configured_Token_Cookie_Options()
    {
        var options = new AbpAntiForgeryOptions();
        options.TokenCookie.Name = "CUSTOM-XSRF";
        options.TokenCookie.Path = "/app";
        options.TokenCookie.Domain = "example.com";
        options.TokenCookie.Secure = true;
        options.TokenCookie.HttpOnly = true;
        options.TokenCookie.Expiration = TimeSpan.FromHours(2);

        var manager = new AbpAntiForgeryManager(MsOptions.Create(options));
        var httpContext = MvcTestHttpContextFactory.Create(
            OwinTestHelper.CreateContext(),
            out var responseState
        );

        manager.SetCookie(httpContext);

        Assert.Null(responseState.Cookies["XSRF-TOKEN"]);
        var tokenCookie = responseState.Cookies["CUSTOM-XSRF"];
        Assert.NotNull(tokenCookie);
        Assert.True(tokenCookie.HttpOnly);
        Assert.True(tokenCookie.Secure);
        Assert.Equal("/app", tokenCookie.Path);
        Assert.Equal("example.com", tokenCookie.Domain);
        Assert.InRange(
            tokenCookie.Expires,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(3)
        );
    }

    [Fact]
    public void Manager_Should_Not_Set_Cookies_When_Disabled()
    {
        var options = new AbpAntiForgeryOptions { IsEnabled = false };
        var manager = new AbpAntiForgeryManager(MsOptions.Create(options));
        var httpContext = MvcTestHttpContextFactory.Create(
            OwinTestHelper.CreateContext(),
            out var responseState
        );

        manager.SetCookie(httpContext);

        Assert.Null(responseState.Cookies["__RequestVerificationToken"]);
        Assert.Null(responseState.Cookies["XSRF-TOKEN"]);
    }

    [Fact]
    public async Task Post_With_Xsrf_Token_Header_And_Validation_Cookie_Should_Succeed()
    {
        var manager = new AbpAntiForgeryManager(MsOptions.Create(new AbpAntiForgeryOptions()));
        var tokenHttpContext = MvcTestHttpContextFactory.Create(
            OwinTestHelper.CreateContext(),
            out var tokenState
        );
        manager.SetCookie(tokenHttpContext);
        var validationCookie = tokenState.Cookies["__RequestVerificationToken"].Value;
        var xsrfToken = tokenState.Cookies["XSRF-TOKEN"].Value;

        using var client = MvcTestClient.Create(action: "AntiForgeryPost");
        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            configure: context =>
            {
                context.Request.Headers.SetValues(
                    "Cookie",
                    new[] { "__RequestVerificationToken=" + validationCookie }
                );
                context.Request.Headers.Set("RequestVerificationToken", xsrfToken);
            }
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Explicit_Validate_Attribute_Should_Validate_Ignored_Methods()
    {
        using var client = MvcTestClient.Create(action: "AntiForgeryForcedGet");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            configure: context => context.Request.Headers.SetValues(
                "Cookie",
                new[] { "__RequestVerificationToken=validation" }
            )
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
    }
}
