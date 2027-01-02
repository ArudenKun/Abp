using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using Owin;
using Volo.Abp.AspNet.Mvc.Auditing;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Uow;
using Volo.Abp.AspNet.Mvc.Validation;
using Volo.Abp.MultiTenancy;
using Volo.Abp.MultiTenancy.ConfigurationStore;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcPipelineTests
{
    [Fact]
    public async Task Simple_Action_Should_Return_Content()
    {
        using var client = MvcTestClient.Create("MvcTest", "Simple");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(path: "/MvcTest/Simple"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("simple", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.IsAssignableFrom<MvcTestController>(result.Controller);
        Assert.NotNull(result.Controller);
        Assert.NotEqual(typeof(MvcTestController), result.Controller!.GetType());
    }

    [Fact]
    public async Task Controller_Should_Resolve_From_Request_Scope_And_Be_Disposed()
    {
        using var client = MvcTestClient.Create("MvcTest", "Simple");

        var first = await client.InvokeAsync();
        var firstController = Assert.IsAssignableFrom<MvcTestController>(first.Controller);
        var firstDependency = client.State.ScopedDependency;

        Assert.NotNull(firstDependency);
        Assert.True(firstDependency!.IsDisposed);
        Assert.True(firstController.IsDisposed);

        var second = await client.InvokeAsync();
        var secondController = Assert.IsAssignableFrom<MvcTestController>(second.Controller);
        var secondDependency = client.State.ScopedDependency;

        Assert.NotNull(secondDependency);
        Assert.NotSame(firstDependency, secondDependency);
        Assert.NotEqual(firstDependency.Id, secondDependency!.Id);
        Assert.True(secondDependency.IsDisposed);
        Assert.True(secondController.IsDisposed);
    }

    [Fact]
    public async Task Controllers_Should_Be_Registered_Conventionally_As_Transient()
    {
        using var client = MvcTestClient.Create("MvcTest", "Simple");

        var provider = client.Host.Bootstrapper.ServiceProvider;
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var controller1 = scope1.ServiceProvider.GetService<MvcTestController>();
        var controller2 = scope1.ServiceProvider.GetService<MvcTestController>();
        var controller3 = scope2.ServiceProvider.GetService<MvcTestController>();

        Assert.NotNull(controller1);
        Assert.NotNull(controller2);
        Assert.NotNull(controller3);
        Assert.NotSame(controller1, controller2);
        Assert.NotSame(controller1, controller3);
        Assert.NotNull(scope1.ServiceProvider.GetService<PlainMvcController>());
    }

    [Fact]
    public async Task Remote_Stream_Content_Action_Should_Return_File()
    {
        using var client = MvcTestClient.Create("MvcTest", "RemoteFile");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(path: "/MvcTest/RemoteFile"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("text/plain", result.Response.ContentType);
        Assert.Contains("Report.txt", result.Response.Headers["Content-Disposition"]);
        Assert.Equal("remote-file-bytes", System.Text.Encoding.UTF8.GetString(result.Response.OutputStream.ToArray()));
    }

    [Fact]
    public async Task Async_Remote_Stream_Content_Action_Should_Return_File()
    {
        using var client = MvcTestClient.Create("MvcTest", "AsyncRemoteFile");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(path: "/MvcTest/AsyncRemoteFile"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("text/plain", result.Response.ContentType);
        Assert.Contains("AsyncReport.txt", result.Response.Headers["Content-Disposition"]);
        Assert.Equal("async-remote-file-bytes", System.Text.Encoding.UTF8.GetString(result.Response.OutputStream.ToArray()));
    }

    [Fact]
    public async Task Plain_Mvc_Controller_Should_Be_Resolved_From_Di()
    {
        using var client = MvcTestClient.Create("PlainMvc", "Simple");

        var result = await client.InvokeAsync();

        Assert.Null(result.Exception);
        Assert.Equal("plain", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.IsType<PlainMvcController>(result.Controller);
    }

    [Fact]
    public async Task Abp_Controller_Should_Expose_Abp_Services()
    {
        using var client = MvcTestClient.Create("MvcTest", "ContextProbe");

        var result = await client.InvokeAsync();

        Assert.Null(result.Exception);
        Assert.Equal("probe", result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.NotNull(client.State.HasCurrentUnitOfWork);
        Assert.NotNull(client.State.ScopedDependencyId);
    }

    [Fact]
    public async Task Json_Action_Should_Return_CamelCased_Json_By_Default()
    {
        using var client = MvcTestClient.Create("MvcTest", "JsonData");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            path: "/MvcTest/JsonData"
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("application/json", result.Response.ContentType);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.Equal("Alice", (string?)json["name"]);
        Assert.Equal(30, (int?)json["age"]);
        Assert.Null(json["result"]);
        Assert.Null(json["success"]);
        Assert.Null(json["__abp"]);
    }

    [Fact]
    public async Task Json_Action_Should_Use_Modern_Response_Shape_By_Default()
    {
        using var client = MvcTestClient.Create("MvcTest", "ExplicitUnwrappedJson");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var json = JObject.Parse(result.Response.BodyText);
        Assert.Equal(42, (int?)json["value"]);
        Assert.Null(json["result"]);
        Assert.Null(json["success"]);
    }

    [Fact]
    public async Task Json_Action_Should_Wrap_Data_When_Legacy_Ajax_Response_Is_Enabled()
    {
        var client = MvcTestClient.Create(
            "MvcTest",
            "JsonData",
            configureServices: services => services.Configure<AbpAspNetOptions>(
                options => options.UseLegacyAjaxResponse = true
            )
        );

        try
        {
            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

            Assert.Null(result.Exception);
            var json = JObject.Parse(result.Response.BodyText);
            Assert.True((bool?)json["success"]);
            Assert.True((bool?)json["__abp"]);
            Assert.Equal(JTokenType.Null, json["error"]?.Type);
            Assert.Equal("Alice", (string?)json["result"]?["name"]);
            Assert.Equal(30, (int?)json["result"]?["age"]);
        }
        finally
        {
            client.Dispose();
        }
    }

    [Fact]
    public async Task AbpJson_Should_Respect_Explicit_Wrap_Arguments_Over_Option()
    {
        var client = MvcTestClient.Create(
            "MvcTest",
            "ExplicitWrappedJson",
            configureServices: services => services.Configure<AbpAspNetOptions>(
                options => options.UseLegacyAjaxResponse = false
            )
        );

        try
        {
            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

            var json = JObject.Parse(result.Response.BodyText);
            Assert.True((bool?)json["success"]);
            Assert.Equal(42, (int?)json["result"]?["value"]);
        }
        finally
        {
            client.Dispose();
        }
    }

    [Fact]
    public async Task AbpJson_Should_Allow_Disabling_CamelCase()
    {
        using var client = MvcTestClient.Create("MvcTest", "ExplicitCamelDisabledJson");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        var json = JObject.Parse(result.Response.BodyText);
        Assert.Equal("value", (string?)json["PascalName"]);
        Assert.Null(json["pascalName"]);
    }

    [Fact]
    public async Task Async_Action_Should_Execute_And_Return_Json()
    {
        using var client = MvcTestClient.Create("MvcTest", "AsyncJson");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.True((bool?)json["asyncValue"]);
        Assert.True(client.State.ActionExecuted);
    }

    [Fact]
    public async Task Owin_Tenant_And_Culture_Should_Propagate_To_Controller_Action()
    {
        var tenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            using var client = MvcTestClient.Create(
                "MvcTest",
                "ContextProbe",
                configureServices: services =>
                {
                    services.Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
                    services.Configure<AbpDefaultTenantStoreOptions>(options =>
                    {
                        options.Tenants = new[]
                        {
                            new TenantConfiguration(tenantId, "acme")
                            {
                                NormalizedName = "ACME"
                            }
                        };
                    });
                }
            );

            var owinContext = OwinTestHelper.CreateContext(
                path: "/MvcTest/ContextProbe",
                acceptLanguage: "fr-FR"
            );
            owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

            var result = await client.InvokeAsync(owinContext);

            Assert.Null(result.Exception);
            Assert.Equal(200, result.Response.StatusCode);
            Assert.True(client.State.ActionExecuted);
            Assert.Equal(tenantId, client.State.TenantId);
            Assert.Equal("acme", client.State.TenantName);
            Assert.Equal("fr", client.State.CultureName);
            Assert.Equal("fr", client.State.UICultureName);
            Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
            Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void Static_Mvc_Registration_Should_Be_Installed_And_Cleaned_Up()
    {
        var host = MvcTestOwinHost.Create();
        try
        {
            Assert.IsType<AbpMvcControllerFactory>(ControllerBuilder.Current.GetControllerFactory());

            var filterInstances = GlobalFilters.Filters.Select(filter => filter.Instance).ToArray();
            Assert.Contains(filterInstances, filter => filter is AbpMvcAuthorizeFilter);
            Assert.Contains(filterInstances, filter => filter is Volo.Abp.AspNet.Mvc.Features.AbpMvcFeatureFilter);
            Assert.Contains(filterInstances, filter => filter is Volo.Abp.AspNet.Mvc.Features.AbpMvcGlobalFeatureFilter);
            Assert.Contains(filterInstances, filter => filter is AbpMvcAuditFilter);
            Assert.Contains(filterInstances, filter => filter is AbpMvcValidationFilter);
            Assert.Contains(filterInstances, filter => filter is AbpMvcUowFilter);
            Assert.Contains(filterInstances, filter => filter is AbpMvcExceptionFilter);
            Assert.Contains(filterInstances, filter => filter is AbpMvcErrorPageFilter);
        }
        finally
        {
            host.Dispose();
        }

        Assert.IsType<DefaultControllerFactory>(ControllerBuilder.Current.GetControllerFactory());

        var remainingInstances = GlobalFilters.Filters.Select(filter => filter.Instance).ToArray();
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcAuthorizeFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is Volo.Abp.AspNet.Mvc.Features.AbpMvcFeatureFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is Volo.Abp.AspNet.Mvc.Features.AbpMvcGlobalFeatureFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcAuditFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcValidationFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcUowFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcExceptionFilter);
        Assert.DoesNotContain(remainingInstances, filter => filter is AbpMvcErrorPageFilter);
    }
}
