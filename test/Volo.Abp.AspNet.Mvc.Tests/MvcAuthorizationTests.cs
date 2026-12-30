using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Http;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcAuthorizationTests
{
    private static MvcTestClient CreateClient(
        string action,
        FakePermissionChecker? permissionChecker = null,
        string controller = "MvcTest",
        bool enableAuthorization = true,
        bool legacy = false)
    {
        var checker = permissionChecker ?? new FakePermissionChecker();

        return MvcTestClient.Create(
            controller,
            action,
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IPermissionChecker>(checker));
                services.Configure<AbpAspNetMvcOptions>(options =>
                    options.EnableAuthorization = enableAuthorization);
                services.Configure<AbpAspNetOptions>(options =>
                    options.UseLegacyAjaxResponse = legacy);
            }
        );
    }

    [Fact]
    public async Task Json_Permission_Action_Should_Return_401_For_Anonymous_User()
    {
        var checker = new FakePermissionChecker("Test.Permission");
        using var client = CreateClient("PermissionJson", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(401, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.True(result.Response.SuppressFormsAuthenticationRedirect);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.Equal(JTokenType.Null, json["error"]?["details"]?.Type);
        Assert.NotNull(json["error"]);
        Assert.False(client.State.ActionExecuted);
        Assert.Empty(checker.CheckedPermissions);
    }

    [Fact]
    public async Task Json_Permission_Action_Should_Return_403_For_Authenticated_User_Without_Permission()
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient("PermissionJson", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(403, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.NotNull(json["error"]);
        Assert.False(client.State.ActionExecuted);
        Assert.Contains("Test.Permission", checker.CheckedPermissions);
    }

    [Fact]
    public async Task Json_Permission_Action_Should_Execute_When_Permission_Is_Granted()
    {
        var checker = new FakePermissionChecker("Test.Permission");
        using var client = CreateClient("PermissionJson", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True((bool?)JObject.Parse(result.Response.BodyText)["ok"]);
        Assert.True(client.State.ActionExecuted);
        Assert.Contains("Test.Permission", checker.CheckedPermissions);
    }

    [Fact]
    public async Task Non_Json_Permission_Action_Should_Return_403_Without_Json_Error_Format()
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient("PermissionContent", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(403, result.Response.StatusCode);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.Equal(string.Empty, result.Response.BodyText);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Non_Json_Permission_Action_Should_Return_401_For_Anonymous_User()
    {
        using var client = CreateClient("PermissionContent");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(401, result.Response.StatusCode);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.Equal(string.Empty, result.Response.BodyText);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Legacy_Error_Response_Should_Be_Used_On_Authorization_Failure_When_Enabled()
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient("PermissionJson", checker, legacy: true);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(403, result.Response.StatusCode);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.False((bool?)json["success"]);
        Assert.True((bool?)json["unAuthorizedRequest"]);
        Assert.True((bool?)json["__abp"]);
        Assert.NotNull(json["error"]);
        Assert.Equal(JTokenType.Null, json["error"]?["details"]?.Type);
    }

    [Fact]
    public async Task Authenticated_Only_Attribute_Should_Require_Authentication()
    {
        using var client = CreateClient("AuthenticatedOnly");

        var anonymousResult = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAnonymous()
        ));
        Assert.Equal(401, anonymousResult.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);

        client.State.ActionExecuted = false;
        var authenticatedResult = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));
        Assert.Equal(200, authenticatedResult.Response.StatusCode);
        Assert.Equal("authenticated", authenticatedResult.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Any_Permission_Should_Require_At_Least_One_Permission()
    {
        var checker = new FakePermissionChecker("P1");
        using var client = CreateClient("AnyPermission", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("any", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.Contains("P1", checker.CheckedPermissions);
    }

    [Fact]
    public async Task Any_Permission_Should_Fail_When_None_Is_Granted()
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient("AnyPermission", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(403, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
        Assert.Contains("P1", checker.CheckedPermissions);
        Assert.Contains("P2", checker.CheckedPermissions);
    }

    [Fact]
    public async Task RequireAllPermissions_Should_Fail_When_Only_One_Is_Granted()
    {
        var checker = new FakePermissionChecker("P1");
        using var client = CreateClient("AllPermissions", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(403, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
        Assert.Contains("P1", checker.CheckedPermissions);
        Assert.Contains("P2", checker.CheckedPermissions);
    }

    [Fact]
    public async Task RequireAllPermissions_Should_Execute_When_All_Are_Granted()
    {
        var checker = new FakePermissionChecker("P1", "P2");
        using var client = CreateClient("AllPermissions", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("all", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
    }

    [Theory]
    [InlineData("ModernAllowAnonymous")]
    [InlineData("MvcAllowAnonymous")]
    public async Task AllowAnonymous_Should_Override_Permission_Requirement(string action)
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient(action, checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("anonymous", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.Empty(checker.CheckedPermissions);
    }

    [Fact]
    public async Task Class_Level_Authorization_Should_Apply_To_Actions_And_AllowAnonymous_Should_Override()
    {
        var checker = new FakePermissionChecker("Class.Permission");
        using var client = CreateClient("Index", checker, controller: "AuthorizedClass");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("class-authorized", result.Response.BodyText);
        Assert.Contains("Class.Permission", checker.CheckedPermissions);

        client.State.ActionExecuted = false;
        var anonymousActionClient = CreateClient("Public", new FakePermissionChecker(), controller: "AuthorizedClass");
        using (anonymousActionClient)
        {
            var publicResult = await anonymousActionClient.InvokeAsync(OwinTestHelper.CreateContext(
                method: "GET",
                user: TestPrincipals.CreateAnonymous()
            ));

            Assert.Equal(200, publicResult.Response.StatusCode);
            Assert.Equal("public", publicResult.Response.BodyText);
            Assert.True(anonymousActionClient.State.ActionExecuted);
        }
    }

    [Fact]
    public async Task Modern_Authorize_Attribute_Should_Require_Authentication()
    {
        using var client = CreateClient("ModernAuthorize");

        var anonymousResult = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Null(anonymousResult.Exception);
        Assert.Equal(401, anonymousResult.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);

        var authenticatedResult = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Null(authenticatedResult.Exception);
        Assert.Equal(200, authenticatedResult.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Authorization_Can_Be_Disabled_By_Option()
    {
        var checker = new FakePermissionChecker();
        using var client = CreateClient("PermissionJson", checker, enableAuthorization: false);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
        Assert.Empty(checker.CheckedPermissions);
    }
}
