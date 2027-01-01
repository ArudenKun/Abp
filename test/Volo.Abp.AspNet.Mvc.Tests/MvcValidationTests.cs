using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.Validation;
using Volo.Abp.Http;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcValidationTests
{
    [Fact]
    public async Task Invalid_ModelState_Should_Return_400_Json_Validation_Error_And_Not_Execute_Action()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Required",
            configureServices: services => services.Configure<AbpAspNetOptions>(
                options => options.UseLegacyAjaxResponse = false
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        var json = JObject.Parse(result.Response.BodyText);
        var validationErrors = Assert.IsType<JArray>(json["error"]?["validationErrors"]);
        Assert.NotEmpty(validationErrors);
        Assert.Contains(
            validationErrors,
            error => ((string?)error["message"])?.Contains("Name") == true ||
                     ((string?)error["message"])?.Contains("required") == true
        );
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Invalid_ModelState_On_View_Action_Should_Not_Throw_And_Should_Let_Controller_Render_Form()
    {
        using var client = MvcTestClient.Create("MvcTest", "RequiredView");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.True(client.State.ActionExecuted);
        var controller = Assert.IsAssignableFrom<Controller>(result.Controller);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal(200, result.Response.StatusCode);
    }

    [Fact]
    public async Task Invalid_ModelState_On_Ajax_View_Action_Should_Return_400_Json_Validation_Error()
    {
        using var client = MvcTestClient.Create("MvcTest", "RequiredView");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name=",
            configure: context => context.Request.Headers["X-Requested-With"] = "XMLHttpRequest"
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.Equal("true", result.Response.Headers[AbpHttpConsts.AbpErrorFormat]);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Valid_ModelState_Should_Execute_Action()
    {
        using var client = MvcTestClient.Create("MvcTest", "Required");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name=Alice"
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("Alice", (string?)JObject.Parse(result.Response.BodyText)["input"]);
        Assert.True(client.State.ActionExecuted);
        Assert.Equal("Alice", client.State.ModelName);
    }

    [Fact]
    public async Task DisableValidation_Should_Skip_ModelState_Validation()
    {
        using var client = MvcTestClient.Create("MvcTest", "DisabledValidation");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task DisableValidation_On_Controller_Should_Skip_ModelState_Validation()
    {
        using var client = MvcTestClient.Create("ValidationDisabled", "Required");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Disabling_Validation_By_Option_Should_Allow_Invalid_ModelState()
    {
        using var client = MvcTestClient.Create(
            "MvcTest",
            "Required",
            configureServices: services => services.Configure<AbpAspNetMvcOptions>(
                options => options.EnableValidation = false
            )
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Plain_Mvc_Controller_With_Invalid_ModelState_Should_Be_Validated()
    {
        using var client = MvcTestClient.Create("PlainMvc", "Required");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.Name="
        ));

        Assert.Null(result.Exception);
        Assert.Equal(400, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
    }

    [Fact]
    public void ModelStateValidator_Should_Convert_Errors_To_AbpValidationException()
    {
        var validator = new AbpMvcModelStateValidator();
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("Name", "Name is required.");

        var exception = Assert.Throws<AbpValidationException>(() => validator.Validate(modelState));

        var error = Assert.Single(exception.ValidationErrors);
        Assert.Equal("Name is required.", error.ErrorMessage);
        Assert.Contains("Name", error.MemberNames);
    }

    [Fact]
    public void ModelStateValidator_Should_Use_Exception_Message_When_Error_Message_Is_Empty()
    {
        var validator = new AbpMvcModelStateValidator();
        var modelState = new ModelStateDictionary();
        modelState.AddModelError("Age", new System.InvalidOperationException("Age failed."));

        var exception = Assert.Throws<AbpValidationException>(() => validator.Validate(modelState));

        var error = Assert.Single(exception.ValidationErrors);
        Assert.Equal("Age failed.", error.ErrorMessage);
        Assert.Contains("Age", error.MemberNames);
    }

    [Fact]
    public void ModelStateValidator_Should_Ignore_Valid_ModelState()
    {
        var validator = new AbpMvcModelStateValidator();
        var modelState = new ModelStateDictionary();

        validator.Validate(modelState);

        Assert.True(modelState.IsValid);
    }

    [Fact]
    public async Task Method_Invocation_Validator_Should_Validate_Arguments_When_ModelState_Is_Valid()
    {
        using var host = MvcTestOwinHost.Create();
        var services = host.Bootstrapper.ServiceProvider;
        var accessor = services.GetRequiredService<AbpMvcServiceProviderAccessor>();
        var filter = new AbpMvcValidationFilter(accessor);

        var state = services.GetRequiredService<TestState>();
        var controller = new MvcTestController(new ScopedTestDependency(), state);

        var owinContext = OwinTestHelper.CreateContext(method: "POST");
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);

        var method = typeof(MvcTestController).GetMethod(nameof(MvcTestController.Required))!;
        var descriptor = new ReflectedActionDescriptor(
            method,
            "Required",
            new ReflectedControllerDescriptor(typeof(MvcTestController))
        );

        var controllerContext = new ControllerContext(
            httpContext,
            new RouteData(),
            controller
        );
        controller.ControllerContext = controllerContext;

        var actionContext = new ActionExecutingContext(
            controllerContext,
            descriptor,
            new Dictionary<string, object?>
            {
                ["input"] = new ValidationInput()
            }
        );

        var exception = Assert.Throws<AbpValidationException>(
            () => filter.OnActionExecuting(actionContext)
        );

        Assert.NotEmpty(exception.ValidationErrors);
    }
}
