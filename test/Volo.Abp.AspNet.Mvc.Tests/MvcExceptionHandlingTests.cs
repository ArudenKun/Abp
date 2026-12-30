using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcExceptionHandlingTests
{
    [Fact]
    public async Task Json_Exception_Should_Return_Modern_Error_Response_By_Default()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowJson",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Equal("application/json", result.Response.ContentType);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.True(result.Response.SuppressFormsAuthenticationRedirect);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.NotNull(json["error"]);
        Assert.Null(json["success"]);
        Assert.Null(json["result"]);
        Assert.Null(json["__abp"]);
        Assert.True(client.State.ActionExecuted);

        var context = Assert.Single(notifier.Contexts);
        Assert.IsType<InvalidOperationException>(context.Exception);
        Assert.Equal("boom-json", context.Exception.Message);
        Assert.True(context.Handled);
    }

    [Fact]
    public async Task Json_Exception_Should_Return_Legacy_Ajax_Response_When_Enabled()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowJson",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
                services.Configure<AbpAspNetOptions>(options => options.UseLegacyAjaxResponse = true);
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.False((bool?)json["success"]);
        Assert.True((bool?)json["__abp"]);
        Assert.False((bool?)json["unAuthorizedRequest"]);
        Assert.Equal(JTokenType.Null, json["result"]?.Type);
        Assert.NotNull(json["error"]);
        Assert.Equal(JTokenType.Null, json["error"]?["details"]?.Type);
        Assert.Single(notifier.Contexts);
    }

    [Fact]
    public async Task Validation_Exception_Should_Return_400_With_Validation_Errors()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowValidation",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        var validationErrors = Assert.IsType<JArray>(json["error"]?["validationErrors"]);
        var validationError = validationErrors.OfType<JObject>().Single();
        Assert.Equal("bad", (string?)validationError["message"]);
        Assert.Contains("name", validationError["members"]!.Values<string>());
        Assert.Single(notifier.Contexts);
    }

    [Fact]
    public async Task Validation_Exception_Should_Return_Legacy_Validation_Error_Shape_When_Enabled()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowValidation",
            configureServices: services => services.Configure<AbpAspNetOptions>(
                options => options.UseLegacyAjaxResponse = true
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Equal(400, result.Response.StatusCode);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.False((bool?)json["success"]);
        var validationErrors = Assert.IsType<JArray>(json["error"]?["validationErrors"]);
        var validationError = validationErrors.OfType<JObject>().Single();
        Assert.Equal("bad", (string?)validationError["message"]);
        Assert.Contains("name", validationError["members"]!.Values<string>());
    }

    [Fact]
    public async Task Authorization_Exception_Should_Return_401_For_Anonymous_User()
    {
        using var client = MvcTestClient.Create("MvcTest", "ThrowAuthorization");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAnonymous()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(401, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.NotNull(json["error"]);
    }

    [Fact]
    public async Task Authorization_Exception_Should_Return_403_For_Authenticated_User()
    {
        using var client = MvcTestClient.Create("MvcTest", "ThrowAuthorization");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Null(result.Exception);
        Assert.Equal(403, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.NotNull(json["error"]);
    }

    [Fact]
    public async Task EntityNotFoundException_Should_Return_404()
    {
        using var client = MvcTestClient.Create("MvcTest", "ThrowEntityNotFound");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(404, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
    }

    [Fact]
    public async Task Non_Json_Exception_Should_Be_Left_To_The_Standard_Pipeline()
    {
        var notifier = new RecordingExceptionNotifier();
        var loggerProvider = new RecordingLoggerProvider();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Throw",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
                services.AddSingleton<ILoggerProvider>(loggerProvider);
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        var exception = Assert.IsType<InvalidOperationException>(result.Exception);
        Assert.Equal("boom", exception.Message);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.Equal(string.Empty, result.Response.BodyText);
        Assert.Empty(notifier.Contexts);
        Assert.Contains(
            loggerProvider.Entries,
            entry => entry.CategoryName.Contains(nameof(AbpMvcExceptionFilter))
        );
    }

    [Fact]
    public async Task Ajax_Request_Should_Handle_Non_Json_Action_Exceptions_As_Json_Error()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Throw",
            configureServices: services =>
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier))
        );

        var owinContext = OwinTestHelper.CreateContext(method: "GET", configure: context =>
        {
            context.Request.Headers["X-Requested-With"] = "XMLHttpRequest";
        });

        var result = await client.InvokeAsync(owinContext);

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.NotNull(JObject.Parse(result.Response.BodyText)["error"]);
        Assert.Single(notifier.Contexts);
    }

    [Fact]
    public async Task Accept_Json_Request_Should_Handle_Non_Json_Action_Exceptions_As_Json_Error()
    {
        using var client = MvcTestClient.Create("MvcTest", "Throw");

        var owinContext = OwinTestHelper.CreateContext(method: "GET", configure: context =>
        {
            context.Request.Headers["Accept"] = "application/json";
        });

        var result = await client.InvokeAsync(owinContext);

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.NotNull(JObject.Parse(result.Response.BodyText)["error"]);
    }

    [Fact]
    public async Task Exception_Handling_Can_Be_Disabled_By_Option()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowJson",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
                services.Configure<AbpAspNetMvcOptions>(options => options.EnableExceptionHandling = false);
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var exception = Assert.IsType<InvalidOperationException>(result.Exception);
        Assert.Equal("boom-json", exception.Message);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.Equal(string.Empty, result.Response.BodyText);
        Assert.Empty(notifier.Contexts);
    }
}
