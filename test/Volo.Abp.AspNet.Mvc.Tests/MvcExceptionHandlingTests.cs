using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Owin.Web;
using Volo.Abp.Domain.Entities;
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
    public async Task Non_Json_Exception_Should_Render_Html_Error_Page()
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

        Assert.Null(result.Exception);
        Assert.Equal(500, result.Response.StatusCode);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(result.Response.SuppressFormsAuthenticationRedirect);
        Assert.True(client.State.ActionExecuted);

        var context = Assert.Single(notifier.Contexts);
        Assert.IsType<InvalidOperationException>(context.Exception);
        Assert.True(context.Handled);
        Assert.Contains(
            loggerProvider.Entries,
            entry => entry.CategoryName.Contains(nameof(AbpMvcExceptionFilter))
        );
    }

    [Fact]
    public async Task Entity_Not_Found_Html_Exception_Should_Render_Not_Found_Page_With_404()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowEntityNotFoundView",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Equal(404, result.Response.StatusCode);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(client.State.ActionExecuted);
        Assert.Single(notifier.Contexts);
    }

    [Fact]
    public async Task User_Friendly_Html_Exception_Should_Render_Error_Page_With_Mapped_Status()
    {
        var notifier = new RecordingExceptionNotifier();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "ThrowUserFriendly",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            }
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Equal(403, result.Response.StatusCode);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(client.State.ActionExecuted);
        Assert.Single(notifier.Contexts);
    }

    [Fact]
    public void Html_Exception_Filter_Should_Use_Configured_Error_View_Model()
    {
        var context = InvokeHtmlExceptionFilter(
            nameof(MvcTestController.Throw),
            new InvalidOperationException("boom")
        );

        Assert.True(context.ExceptionHandled);
        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/Error.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(500, model.HttpStatusCode);
        Assert.False(model.IsUserFriendly);
    }

    [Fact]
    public void Html_Not_Found_Exception_Filter_Should_Use_Configured_NotFound_View()
    {
        var context = InvokeHtmlExceptionFilter(
            nameof(MvcTestController.ThrowEntityNotFoundView),
            new EntityNotFoundException(typeof(object), 42)
        );

        Assert.True(context.ExceptionHandled);
        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/NotFound.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(404, model.HttpStatusCode);
    }

    [Fact]
    public void Html_UserFriendly_Exception_Filter_Should_Keep_Safe_Message_For_View()
    {
        var context = InvokeHtmlExceptionFilter(
            nameof(MvcTestController.ThrowUserFriendly),
            new UserFriendlyException("Friendly page error", "42", "Friendly details")
        );

        Assert.True(context.ExceptionHandled);
        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/Error.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(403, model.HttpStatusCode);
        Assert.True(model.IsUserFriendly);
        Assert.Equal("Friendly page error", model.ErrorInfo?.Message);
        Assert.Equal("Friendly details", model.ErrorInfo?.Details);
    }

    [Fact]
    public async Task Missing_Controller_Html_Request_Should_Render_Not_Found_Page_Without_Exception()
    {
        var notifier = new RecordingExceptionNotifier();
        var loggerProvider = new RecordingLoggerProvider();
        using var client = MvcTestClient.Create(
            "MissingController",
            "Index",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
                services.AddSingleton<ILoggerProvider>(loggerProvider);
            }
        );

        var result = await client.InvokeAsync(
            OwinTestHelper.CreateContext(method: "GET", path: "/a")
        );

        Assert.Null(result.Exception);
        Assert.Equal(404, result.Response.StatusCode);
        Assert.Equal("text/html; charset=utf-8", result.Response.ContentType);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(result.Response.SuppressFormsAuthenticationRedirect);
        Assert.NotNull(result.Controller);
        Assert.Equal("AbpMvcNotFoundController", result.Controller!.GetType().Name);
        Assert.Empty(notifier.Contexts);
        Assert.Contains(
            loggerProvider.Entries,
            entry =>
                entry.CategoryName.Contains(nameof(AbpMvcControllerFactory)) &&
                entry.LogLevel == LogLevel.Warning &&
                entry.Message.Contains("No MVC controller was found")
        );
    }

    [Fact]
    public async Task Missing_Action_Html_Request_Should_Render_Not_Found_Page_Without_Exception()
    {
        var notifier = new RecordingExceptionNotifier();
        var loggerProvider = new RecordingLoggerProvider();
        using var client = MvcTestClient.Create(
            "MvcTest",
            "MissingAction",
            configureServices: services =>
            {
                services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
                services.AddSingleton<ILoggerProvider>(loggerProvider);
            }
        );

        var result = await client.InvokeAsync(
            OwinTestHelper.CreateContext(method: "GET", path: "/MvcTest/MissingAction")
        );

        Assert.Null(result.Exception);
        Assert.Equal(404, result.Response.StatusCode);
        Assert.Equal("text/html; charset=utf-8", result.Response.ContentType);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(result.Response.SuppressFormsAuthenticationRedirect);
        Assert.Empty(notifier.Contexts);
        Assert.Contains(
            loggerProvider.Entries,
            entry =>
                entry.LogLevel == LogLevel.Warning &&
                entry.Message.Contains("No MVC action") &&
                entry.Message.Contains("MissingAction")
        );
    }

    [Fact]
    public async Task Missing_Controller_Json_Request_Should_Keep_Default_404_Exception()
    {
        using var client = MvcTestClient.Create("MissingController", "Index");

        var result = await client.InvokeAsync(
            OwinTestHelper.CreateContext(
                method: "GET",
                path: "/MissingController/Index",
                configure: context =>
                {
                    context.Request.Headers["Accept"] = "application/json";
                }
            )
        );

        var exception = Assert.IsType<HttpException>(result.Exception);
        Assert.Equal(404, exception.GetHttpCode());
        Assert.Null(result.Controller);
    }

    [Fact]
    public void Html_NotFound_Result_Filter_Should_Use_Configured_NotFound_View()
    {
        var context = InvokeResultFilter(
            nameof(MvcTestController.NotFoundPage),
            new HttpNotFoundResult()
        );

        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/NotFound.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(404, model.HttpStatusCode);
    }

    [Fact]
    public async Task Html_HttpNotFound_Result_Should_Render_Not_Found_Page_With_404()
    {
        using var client = MvcTestClient.Create("MvcTest", "NotFoundPage");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        Assert.Null(result.Exception);
        Assert.Equal(404, result.Response.StatusCode);
        Assert.True(result.Response.TrySkipIisCustomErrors);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Non_Json_Exception_Should_Be_Left_To_The_Standard_Pipeline_When_Html_Error_Pages_Are_Disabled()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Throw",
            configureServices: services => services.Configure<AbpAspNetMvcOptions>(
                options => options.EnableHtmlErrorPages = false
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

        var exception = Assert.IsType<InvalidOperationException>(result.Exception);
        Assert.Equal("boom", exception.Message);
        Assert.Null(result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.Equal(string.Empty, result.Response.BodyText);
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

    [Fact]
    public void WebErrorHandler_Should_Log_Notify_And_Transfer_Unhandled_Exception()
    {
        var notifier = new RecordingExceptionNotifier();
        var loggerProvider = new RecordingLoggerProvider();
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            services.AddSingleton<ILoggerProvider>(loggerProvider);
        });

        var handler = host.Bootstrapper.ServiceProvider.GetRequiredService<IAbpWebErrorHandler>();
        var owinContext = OwinTestHelper.CreateContext(path: "/MvcTest/MissingAction");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out var responseState);

        var handled = handler.TryHandle(httpContext, new InvalidOperationException("boom-unhandled"));

        Assert.True(handled);
        Assert.Equal(500, responseState.StatusCode);
        Assert.Equal("/Error?httpStatusCode=500", responseState.TransferRequestPath);
        Assert.True(httpContext.Items.Contains(AbpAspNetConsts.ErrorPageTransferItemsKey));
        Assert.True(httpContext.Items.Contains(AbpAspNetConsts.ExceptionLoggedItemsKey));

        var notification = Assert.Single(notifier.Contexts);
        Assert.IsType<InvalidOperationException>(notification.Exception);
        Assert.Equal("boom-unhandled", notification.Exception.Message);
        Assert.True(notification.Handled);
        Assert.Contains(
            loggerProvider.Entries,
            entry => entry.CategoryName.Contains(nameof(AbpMvcWebErrorHandler))
        );
    }

    [Fact]
    public void WebErrorHandler_Should_Not_Log_Or_Notify_When_Already_Logged()
    {
        var notifier = new RecordingExceptionNotifier();
        var loggerProvider = new RecordingLoggerProvider();
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IExceptionNotifier>(notifier));
            services.AddSingleton<ILoggerProvider>(loggerProvider);
        });

        var handler = host.Bootstrapper.ServiceProvider.GetRequiredService<IAbpWebErrorHandler>();
        var owinContext = OwinTestHelper.CreateContext(path: "/MvcTest/MissingAction");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out var responseState);
        httpContext.Items[AbpAspNetConsts.ExceptionLoggedItemsKey] = true;

        var handled = handler.TryHandle(httpContext, new InvalidOperationException("already-logged"));

        Assert.True(handled);
        Assert.Equal("/Error?httpStatusCode=500", responseState.TransferRequestPath);
        Assert.Empty(notifier.Contexts);
        Assert.DoesNotContain(
            loggerProvider.Entries,
            entry => entry.CategoryName.Contains(nameof(AbpMvcWebErrorHandler))
        );
    }

    [Fact]
    public void AbpErrorPageOptions_Should_Lookup_Configured_Status_Codes()
    {
        var options = new AbpErrorPageOptions();
        options.ErrorViewUrls["403"] = "~/Views/Shared/Forbidden.cshtml";
        options.ErrorViewUrls["404"] = "~/Views/Shared/CustomNotFound.cshtml";

        Assert.Equal("~/Views/Shared/Forbidden.cshtml", options.GetErrorViewUrl(403));
        Assert.Equal("~/Views/Shared/CustomNotFound.cshtml", options.GetErrorViewUrl(404));
        Assert.Null(options.GetErrorViewUrl(500));
    }

    [Fact]
    public void Html_Exception_Filter_Should_Use_Status_Specific_Mapped_View()
    {
        var context = InvokeHtmlExceptionFilter(
            nameof(MvcTestController.ThrowUserFriendly),
            new UserFriendlyException("Forbidden"),
            services => services.Configure<AbpErrorPageOptions>(options =>
                options.ErrorViewUrls["403"] = "~/Views/Shared/Forbidden.cshtml"
            )
        );

        Assert.True(context.ExceptionHandled);
        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/Forbidden.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(403, model.HttpStatusCode);
        Assert.True(model.IsUserFriendly);
    }

    [Fact]
    public void Html_NotFound_Filter_Should_Use_Status_Specific_Mapped_View()
    {
        var context = InvokeHtmlExceptionFilter(
            nameof(MvcTestController.ThrowEntityNotFoundView),
            new EntityNotFoundException(typeof(object), 42),
            services => services.Configure<AbpErrorPageOptions>(options =>
                options.ErrorViewUrls["404"] = "~/Views/Shared/CustomNotFound.cshtml"
            )
        );

        Assert.True(context.ExceptionHandled);
        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/CustomNotFound.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(404, model.HttpStatusCode);
    }

    [Fact]
    public void Html_Result_Filter_Should_Render_Mapped_Status_Code_View()
    {
        var context = InvokeResultFilter(
            nameof(MvcTestController.NotFoundPage),
            new HttpStatusCodeResult(403),
            services => services.Configure<AbpErrorPageOptions>(options =>
                options.ErrorViewUrls["403"] = "~/Views/Shared/Forbidden.cshtml"
            )
        );

        var view = Assert.IsType<ViewResult>(context.Result);
        Assert.Equal("~/Views/Shared/Forbidden.cshtml", view.ViewName);
        var model = Assert.IsType<AbpMvcErrorViewModel>(view.ViewData.Model);
        Assert.Equal(403, model.HttpStatusCode);
    }

    [Fact]
    public void Html_Result_Filter_Should_Leave_Unmapped_Non_404_Status_Unchanged()
    {
        var original = new HttpStatusCodeResult(403);
        var context = InvokeResultFilter(nameof(MvcTestController.NotFoundPage), original);

        Assert.Same(original, context.Result);
    }

    private static ExceptionContext InvokeHtmlExceptionFilter(
        string methodName,
        Exception exception,
        Action<IServiceCollection>? configureServices = null)
    {
        using var host = MvcTestOwinHost.Create(configureServices: configureServices);
        var services = host.Bootstrapper.ServiceProvider;
        var accessor = services.GetRequiredService<AbpMvcServiceProviderAccessor>();
        var filter = new AbpMvcExceptionFilter(accessor);
        var state = services.GetRequiredService<TestState>();
        var controller = new MvcTestController(new ScopedTestDependency(), state);
        var owinContext = OwinTestHelper.CreateContext(method: "GET");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
        var routeData = new RouteData();
        routeData.Values["controller"] = "MvcTest";
        routeData.Values["action"] = methodName;
        var controllerContext = new ControllerContext(httpContext, routeData, controller);
        controller.ControllerContext = controllerContext;

        var method = typeof(MvcTestController).GetMethod(methodName)!;
        var descriptor = new ReflectedActionDescriptor(
            method,
            methodName,
            new ReflectedControllerDescriptor(typeof(MvcTestController))
        );
        AbpMvcActionHelper.SetActionDescriptor(httpContext, descriptor);

        var context = new ExceptionContext(controllerContext, exception);
        filter.OnException(context);
        return context;
    }

    private static ResultExecutingContext InvokeResultFilter(
        string methodName,
        ActionResult actionResult,
        Action<IServiceCollection>? configureServices = null)
    {
        using var host = MvcTestOwinHost.Create(configureServices: configureServices);
        var services = host.Bootstrapper.ServiceProvider;
        var accessor = services.GetRequiredService<AbpMvcServiceProviderAccessor>();
        var filter = new AbpMvcErrorPageFilter(accessor);
        var state = services.GetRequiredService<TestState>();
        var controller = new MvcTestController(new ScopedTestDependency(), state);
        var owinContext = OwinTestHelper.CreateContext(method: "GET");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
        var routeData = new RouteData();
        routeData.Values["controller"] = "MvcTest";
        routeData.Values["action"] = methodName;
        var controllerContext = new ControllerContext(httpContext, routeData, controller);
        controller.ControllerContext = controllerContext;

        var method = typeof(MvcTestController).GetMethod(methodName)!;
        var descriptor = new ReflectedActionDescriptor(
            method,
            methodName,
            new ReflectedControllerDescriptor(typeof(MvcTestController))
        );
        AbpMvcActionHelper.SetActionDescriptor(httpContext, descriptor);

        var context = new ResultExecutingContext(controllerContext, actionResult);
        filter.OnResultExecuting(context);
        return context;
    }
}
