using System.Net;
using System.Threading.Tasks;
using Microsoft.Owin;
using Volo.Abp.AspNet.Mvc;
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
