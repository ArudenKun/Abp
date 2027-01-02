using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Web;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Owin.Builder;
using Newtonsoft.Json.Linq;
using Owin;
using Volo.Abp.Application.Services;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.WebApi.Authorization;
using Volo.Abp.AspNet.WebApi.Controllers;
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Content;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.Http;
using Volo.Abp.Imaging;
using Volo.Abp.ObjectExtending;
using Volo.Abp.Uow;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.WebApi.Tests;

public class WebApiPipelineTests
{
    [Fact]
    public async Task Conventional_Base_Get_Should_Prefer_GetList_Over_Auxiliary_Get_Actions()
    {
        using var host = CreateHost();

        var response = await host.Client.GetAsync("http://localhost/api/app/CatalogItem");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JArray.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Catalog-A", (string?)json[0]);
        Assert.Equal("Catalog-B", (string?)json[1]);
    }

    [Fact]
    public async Task Conventional_Auxiliary_Actions_Should_Use_Named_Routes()
    {
        using var host = CreateHost();

        var tokenResponse = await host.Client.GetAsync(
            "http://localhost/api/app/CatalogItem/download-token"
        );
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
        Assert.Contains("token", await tokenResponse.Content.ReadAsStringAsync());

        var excelResponse = await host.Client.GetAsync(
            "http://localhost/api/app/CatalogItem/as-excel-file?downloadToken=abc"
        );
        Assert.Equal(HttpStatusCode.OK, excelResponse.StatusCode);
        Assert.Equal("application/vnd.test", excelResponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains(
            "Catalog.xlsx",
            string.Join(";", excelResponse.Content.Headers.GetValues("Content-Disposition"))
        );
        Assert.Equal(new byte[] { 1, 2, 3 }, await excelResponse.Content.ReadAsByteArrayAsync());

        var provider = host.ServiceProvider.GetRequiredService<Volo.Abp.AspNet.WebApi.ProxyScripting.AbpWebApiClientProxyScriptProvider>();
        var script = await provider.GetScriptAsync();
        Assert.Contains("api/app/CatalogItem/download-token", script);
        Assert.Contains("api/app/CatalogItem/as-excel-file", script);
    }

    [Fact]
    public async Task Conventional_AppService_Endpoints_Should_Work_For_Get_And_Post()
    {
        using var host = CreateHost();

        var listResponse = await host.Client.GetAsync("http://localhost/api/app/widget");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listJson = JArray.Parse(await listResponse.Content.ReadAsStringAsync());
        Assert.Equal("Alpha", (string?)listJson[0]);

        var getResponse = await host.Client.GetAsync("http://localhost/api/app/widget/42");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Widget-42", await getResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Conventional_AppService_Complex_Query_Dto_Should_Bind_From_Uri()
    {
        using var host = CreateHost();

        var response = await host.Client.GetAsync("http://localhost/api/app/widget?Filter=empty");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JArray.Parse(await response.Content.ReadAsStringAsync());
        Assert.Empty(json);
    }

    [Fact]
    public async Task Legacy_Dynamic_Service_Routes_Should_Invoke_Actions_By_Name()
    {
        using var host = CreateHost();

        var listResponse = await host.Client.GetAsync(
            "http://localhost/api/services/app/widget/GetList?Filter=empty"
        );
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listJson = JArray.Parse(await listResponse.Content.ReadAsStringAsync());
        Assert.Empty(listJson);

        var getResponse = await host.Client.GetAsync(
            "http://localhost/api/services/app/widget/Get?id=42"
        );
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Widget-42", await getResponse.Content.ReadAsStringAsync());

        var createResponse = await host.Client.PostAsJsonAsync(
            "http://localhost/api/services/app/widget/Create",
            new WidgetInput { Name = "New" }
        );
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        Assert.Contains("Created:New", await createResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Client_Proxy_Script_Should_Describe_Conventional_Service_Actions()
    {
        using var host = CreateHost();

        var provider = host.ServiceProvider.GetRequiredService<Volo.Abp.AspNet.WebApi.ProxyScripting.AbpWebApiClientProxyScriptProvider>();
        var script = await provider.GetScriptAsync();

        Assert.Contains("abp.utils.createNamespace(window, 'abp.services.app.widget')", script);
        Assert.Contains("abp.services.app.widget.getList = function(input, ajaxParams)", script);
        Assert.Contains("abp.services.app.widget.get = function(id, ajaxParams)", script);
        Assert.Contains("abp.services.app.widget.create = function(input, ajaxParams)", script);
        Assert.Contains("abp.services.app.widget.update = function(id, input, ajaxParams)", script);
        Assert.Contains("abp.services.app.widget['delete'] = function(id, ajaxParams)", script);
        Assert.Contains("type: 'POST'", script);
        Assert.Contains("type: 'PUT'", script);
        Assert.Contains("type: 'DELETE'", script);
        Assert.Contains("JSON.stringify(input)", script);
        Assert.Contains("api/app/Widget/' + id", script);
        Assert.Contains("abp.serviceProxyScriptInitialized", script);
        Assert.DoesNotContain("disabledWidget", script);

        var widgetOnly = await provider.GetScriptAsync("app/widget");
        Assert.Contains("abp.services.app.widget.getList", widgetOnly);
        Assert.DoesNotContain("SimpleInput", widgetOnly);
    }

    [Fact]
    public async Task DisableValidation_Should_Skip_Validation_Filter()
    {
        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/ValidateDisabled",
            new CreateWidgetInput { Name = "" }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(string.Empty, (string?)json["name"]);
    }

    [Fact]
    public async Task Legacy_Response_Should_Wrap_Successful_Result()
    {
        using var host = CreateHost(services =>
            services.Configure<AbpAspNetOptions>(o => o.UseLegacyAjaxResponse = true));

        var response = await host.Client.GetAsync("http://localhost/api/app/widget");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.True((bool?)json["__abp"]);
        Assert.True((bool?)json["success"]);
        Assert.Equal("Alpha", (string?)json["result"]![0]);
    }

    [Fact]
    public async Task Audit_Should_Record_Action_And_Handled_Exception()
    {
        var store = new RecordingAuditingStore();
        using var host = CreateHost(services => services.Replace(
            ServiceDescriptor.Singleton<IAuditingStore>(store)
        ));

        var response = await host.Client.GetAsync("http://localhost/api/test/boom");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var log = Assert.Single(store.Logs);
        Assert.Contains(log.Exceptions, ex => ex is InvalidOperationException);
        var action = Assert.Single(log.Actions);
        Assert.Equal(nameof(TestController.Boom), action.MethodName);
    }

    [Fact]
    public async Task Exception_Filter_Should_Use_Request_Principal_For_403()
    {
        using var host = CreateHost();
        host.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
            "Test"
        ));

        var response = await host.Client.GetAsync("http://localhost/api/test/AuthorizationException");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.NotNull(json["error"]);
    }

    [Fact]
    public async Task UnitOfWork_Should_Complete_And_Dispose_After_Action()
    {
        TestController.LastUnitOfWork = null;
        using var host = CreateHost();

        var response = await host.Client.GetAsync("http://localhost/api/test/UowProbe");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(TestController.LastUnitOfWork);
        Assert.True(TestController.LastUnitOfWork!.IsCompleted);
        Assert.True(TestController.LastUnitOfWork.IsDisposed);
    }

    [Fact]
    public async Task Protected_Endpoint_Should_Return_401_For_Anonymous_And_403_For_Forbidden()
    {
        using var host = CreateHost();
        var checker = (TestPermissionChecker)host.ServiceProvider.GetRequiredService<IPermissionChecker>();

        var anonResponse = await host.Client.GetAsync("http://localhost/api/test/protected");
        Assert.Equal(HttpStatusCode.Unauthorized, anonResponse.StatusCode);
        Assert.True(anonResponse.Headers.Contains(AbpHttpConsts.AbpErrorFormat));

        host.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
            "Test"
        ));

        var forbiddenResponse = await host.Client.GetAsync("http://localhost/api/test/protected");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);

        checker.GrantedPermissions.Add("Widgets.Read");
        var okResponse = await host.Client.GetAsync("http://localhost/api/test/protected");
        Assert.Equal(HttpStatusCode.OK, okResponse.StatusCode);
    }

    [Fact]
    public async Task Feature_Action_Should_Return_403_When_Disabled_And_200_When_Enabled()
    {
        var disabledChecker = new FakeFeatureChecker();
        using (var disabledHost = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(disabledChecker))))
        {
            disabledHost.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
                "Test"
            ));

            var disabledResponse = await disabledHost.Client.GetAsync("http://localhost/api/test/FeatureProtected");
            Assert.Equal(HttpStatusCode.Forbidden, disabledResponse.StatusCode);
            Assert.Contains("Test.Feature", disabledChecker.CheckedFeatures);
        }

        using (var enabledHost = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(new FakeFeatureChecker("Test.Feature")))))
        {
            var enabledResponse = await enabledHost.Client.GetAsync("http://localhost/api/test/FeatureProtected");
            Assert.Equal(HttpStatusCode.OK, enabledResponse.StatusCode);
        }
    }

    [Fact]
    public async Task Multiple_Feature_Attributes_Should_Respect_RequiresAll()
    {
        using var host = CreateHost(services =>
            services.Replace(
                ServiceDescriptor.Singleton<IFeatureChecker>(new FakeFeatureChecker("Test.Feature.A"))
            ));
        host.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
            "Test"
        ));

        var anyResponse = await host.Client.GetAsync("http://localhost/api/test/FeatureAny");
        var allResponse = await host.Client.GetAsync("http://localhost/api/test/FeatureAll");

        Assert.Equal(HttpStatusCode.OK, anyResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, allResponse.StatusCode);
    }

    [Fact]
    public async Task Class_Level_Features_Should_Be_Enforced()
    {
        using (var disabledHost = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(new FakeFeatureChecker()))))
        {
            disabledHost.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
                "Test"
            ));
            var disabledResponse = await disabledHost.Client.GetAsync("http://localhost/api/FeatureGated/Feature");
            Assert.True(
                disabledResponse.StatusCode == HttpStatusCode.Forbidden,
                await disabledResponse.Content.ReadAsStringAsync()
            );
        }

        var enabledChecker = new FakeFeatureChecker("Test.ClassFeature");
        using var enabledHost = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(enabledChecker)));
        enabledHost.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
            "Test"
        ));
        var enabledResponse = await enabledHost.Client.GetAsync("http://localhost/api/FeatureGated/Feature");
        Assert.True(
            enabledResponse.StatusCode == HttpStatusCode.OK,
            await enabledResponse.Content.ReadAsStringAsync()
        );
        Assert.Contains("Test.ClassFeature", enabledChecker.CheckedFeatures);
    }

    [Fact]
    public async Task Global_Feature_Class_Should_Return_404_When_Disabled()
    {
        GlobalFeatureManager.Instance.Disable("Test.ApiGlobalClassFeature");

        try
        {
            using var host = CreateHost(services =>
                services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(new FakeFeatureChecker())));
            host.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) },
                "Test"
            ));

            var disabledResponse = await host.Client.GetAsync(
                "http://localhost/api/GlobalFeatureGated/Feature"
            );
            Assert.Equal(HttpStatusCode.NotFound, disabledResponse.StatusCode);

            GlobalFeatureManager.Instance.Enable("Test.ApiGlobalClassFeature");
            var enabledResponse = await host.Client.GetAsync(
                "http://localhost/api/GlobalFeatureGated/Feature"
            );
            Assert.Equal(HttpStatusCode.OK, enabledResponse.StatusCode);
        }
        finally
        {
            GlobalFeatureManager.Instance.Disable("Test.ApiGlobalClassFeature");
        }
    }

    [Fact]
    public async Task Invalid_Model_Should_Return_400_With_RemoteServiceErrorResponse()
    {
        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/validate",
            new CreateWidgetInput { Name = "" }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(response.Headers.Contains(AbpHttpConsts.AbpErrorFormat));
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.NotNull(json["error"]?["validationErrors"]);
    }

    [Fact]
    public async Task ExtraProperties_Should_Be_Normalized_Converted_And_Returned_From_Json()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleWidgetInput, int>("Rank");
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleWidgetInput, string>("Note");

        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/extensible",
            new
            {
                extraProperties = new
                {
                    Rank = "7",
                    Note = "hello"
                }
            }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(7, (int?)json["rank"]);
        Assert.Equal("hello", (string?)json["note"]);
    }

    [Fact]
    public async Task Web_Api_Should_Preserve_ExtraProperties_Dictionary_Key_Casing()
    {
        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/extensibleroundtrip",
            new
            {
                extraProperties = new Dictionary<string, object>
                {
                    ["Isbn"] = "978-1"
                }
            }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("978-1", (string?)json["extraProperties"]?["Isbn"]);
        Assert.Null(json["extraProperties"]?["isbn"]);
    }

    [Fact]
    public async Task ExtraProperties_Should_Be_Validated_Before_Action()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleWidgetInput, string>(
            "Code",
            property => property.Attributes.Add(new RequiredAttribute())
        );

        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/extensible",
            new
            {
                extraProperties = new
                {
                    Rank = 1
                }
            }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.NotNull(json["error"]?["validationErrors"]);
    }

    [Fact]
    public async Task Exception_Should_Return_500_In_Modern_Or_Legacy_Format()
    {
        using (var modernHost = CreateHost())
        {
            var modernResponse = await modernHost.Client.GetAsync("http://localhost/api/test/boom");
            var modernBody = await modernResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.InternalServerError, modernResponse.StatusCode);
            var modernJson = JObject.Parse(modernBody);
            Assert.True(modernJson["error"] != null, modernBody);
        }

        using (var legacyHost = CreateHost(services =>
            services.Configure<AbpAspNetOptions>(o => o.UseLegacyAjaxResponse = true)))
        {
            var legacyResponse = await legacyHost.Client.GetAsync("http://localhost/api/test/boom");
            Assert.Equal(HttpStatusCode.InternalServerError, legacyResponse.StatusCode);
            var legacyJson = JObject.Parse(await legacyResponse.Content.ReadAsStringAsync());
            Assert.False((bool?)legacyJson["success"]);
            Assert.NotNull(legacyJson["error"]);
        }
    }

    [Fact]
    public async Task UnitOfWork_Should_Be_Active_Inside_ApiController_Action()
    {
        using var host = CreateHost();
        var response = await host.Client.GetAsync("http://localhost/api/test/uow");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.True((bool?)json["hasActiveUow"]);
    }

    [Fact]
    public async Task AntiForgery_Should_Skip_Posts_Without_Browser_Cookies()
    {
        using var host = CreateHost();

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/AntiForgeryPost",
            new { value = 1 }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AntiForgery_Should_Reject_Auth_Cookie_Request_Without_Token()
    {
        using var host = CreateHost();
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/test/AntiForgeryPost")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", ".AspNet.ApplicationCookie=authenticated");

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AntiForgery_Should_Reject_Validation_Cookie_Request_Without_Token()
    {
        using var host = CreateHost();
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/test/AntiForgeryPost")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", "__RequestVerificationToken=validation");

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AntiForgery_Should_Allow_Disabled_Attribute_With_Auth_Cookie()
    {
        using var host = CreateHost();
        using var request = new HttpRequestMessage(HttpMethod.Post, "http://localhost/api/test/AntiForgeryDisabledPost")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", ".AspNet.ApplicationCookie=authenticated");

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AntiForgery_Should_Accept_Valid_Xsrf_Header_With_Validation_Cookie()
    {
        using var host = CreateHost();
        string validationCookie;
        string xsrfToken;
        var previousContext = HttpContext.Current;
        try
        {
            HttpContext.Current = new HttpContext(
                new HttpRequest("", "http://localhost/", ""),
                new HttpResponse(new StringWriter())
            );
            global::System.Web.Helpers.AntiForgery.GetTokens(
                null,
                out validationCookie,
                out xsrfToken
            );
        }
        finally
        {
            HttpContext.Current = previousContext;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "http://localhost/api/test/AntiForgeryPost"
        )
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Cookie", "__RequestVerificationToken=" + validationCookie);
        request.Headers.Add("RequestVerificationToken", xsrfToken);

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AntiForgery_Should_Ignore_Get_Requests()
    {
        using var host = CreateHost();
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/api/test/Uow");
        request.Headers.Add("Cookie", ".AspNet.ApplicationCookie=authenticated");

        var response = await host.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ResizeImage_Attribute_Should_Resize_WebApi_Action_Argument()
    {
        var resizer = new RecordingWebApiImageResizer();
        using var host = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IImageResizer>(resizer))
        );

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/Resize",
            new byte[] { 1, 2, 3 }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(Convert.ToBase64String(new byte[] { 9, 8, 7 }), (string?)json["bytes"]);
        var call = Assert.Single(resizer.Calls);
        Assert.Equal(100u, call.Width);
        Assert.Equal(50u, call.Height);
        Assert.Equal(ImageResizeMode.Crop, call.Mode);
        Assert.Equal(new byte[] { 1, 2, 3 }, resizer.LastInputBytes);
    }

    [Fact]
    public async Task CompressImage_Attribute_Should_Compress_WebApi_Action_Argument()
    {
        var compressor = new RecordingWebApiImageCompressor();
        using var host = CreateHost(services =>
            services.Replace(ServiceDescriptor.Singleton<IImageCompressor>(compressor))
        );

        var response = await host.Client.PostAsJsonAsync(
            "http://localhost/api/test/Compress",
            new byte[] { 1, 2, 3 }
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(Convert.ToBase64String(new byte[] { 6, 5, 4 }), (string?)json["bytes"]);
        Assert.Equal(new byte[] { 1, 2, 3 }, compressor.LastInputBytes);
    }

    private sealed class RecordingWebApiImageResizer : IImageResizer
    {
        public List<(uint? Width, uint? Height, ImageResizeMode Mode)> Calls { get; } = new();

        public byte[]? LastInputBytes { get; private set; }

        public Task<ImageResizeResult<Stream>> ResizeAsync(
            Stream stream,
            ImageResizeArgs resizeArgs,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((resizeArgs.Width, resizeArgs.Height, resizeArgs.Mode));
            return Task.FromResult(
                new ImageResizeResult<Stream>(
                    new MemoryStream(new byte[] { 9, 8, 7 }),
                    ImageProcessState.Done
                )
            );
        }

        public Task<ImageResizeResult<byte[]>> ResizeAsync(
            byte[] bytes,
            ImageResizeArgs resizeArgs,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((resizeArgs.Width, resizeArgs.Height, resizeArgs.Mode));
            LastInputBytes = bytes;
            return Task.FromResult(
                new ImageResizeResult<byte[]>(new byte[] { 9, 8, 7 }, ImageProcessState.Done)
            );
        }
    }

    private sealed class RecordingWebApiImageCompressor : IImageCompressor
    {
        public byte[]? LastInputBytes { get; private set; }

        public Task<ImageCompressResult<Stream>> CompressAsync(
            Stream stream,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ImageCompressResult<Stream>(
                    new MemoryStream(new byte[] { 6, 5, 4 }),
                    ImageProcessState.Done
                )
            );
        }

        public Task<ImageCompressResult<byte[]>> CompressAsync(
            byte[] bytes,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            LastInputBytes = bytes;
            return Task.FromResult(
                new ImageCompressResult<byte[]>(new byte[] { 6, 5, 4 }, ImageProcessState.Done)
            );
        }
    }

    [Fact]
    public void Di_Resolved_Controllers_And_AppServices_Should_Receive_LazyServiceProvider()
    {
        using var host = CreateHost(services => services.AddScoped<ScopedPropertyInjectionValue>());
        using var scope = host.ServiceProvider.CreateScope();
        var scopedValue = scope.ServiceProvider.GetRequiredService<ScopedPropertyInjectionValue>();

        var controller = scope.ServiceProvider.GetRequiredService<TestController>();
        Assert.NotNull(controller.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            controller.LazyServiceProvider!.LazyGetRequiredService<ScopedPropertyInjectionValue>()
        );

        var appService = scope.ServiceProvider.GetRequiredService<WidgetAppService>();
        Assert.NotNull(appService.LazyServiceProvider);
        Assert.Same(
            scopedValue,
            appService.LazyServiceProvider.LazyGetRequiredService<ScopedPropertyInjectionValue>()
        );
    }

    [Fact]
    public async Task Fallback_Activated_Controller_Should_Receive_LazyServiceProvider()
    {
        using var host = CreateHost();

        var response = await host.Client.GetAsync("http://localhost/api/FallbackProperty/Probe");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        Assert.True((bool?)json["hasLazyServiceProvider"]);
    }

    [Fact]
    public async Task Fallback_Conventional_Service_Should_Receive_LazyServiceProvider()
    {
        using var host = CreateHost();

        var response = await host.Client.GetAsync(
            "http://localhost/api/app/fallbackconventional"
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("injected", await response.Content.ReadAsStringAsync());
    }

    private static TestHost CreateHost(Action<IServiceCollection>? configureServices = null)
    {
        var app = new AppBuilder();
        var config = new HttpConfiguration();
        config.MapHttpAttributeRoutes();

        var host = new TestHost();

        app.Use(async (ctx, next) =>
        {
            if (host.Principal != null)
            {
                ctx.Authentication.User = host.Principal;
            }

            await next();
        });

        var previousConfigureServicesAction = AbpAspNetWebApiTestModule.ConfigureServicesAction;
        AbpAspNetWebApiTestModule.ConfigureServicesAction =
            context => configureServices?.Invoke(context.Services);
        try
        {
            app.UseAbp<AbpAspNetWebApiTestModule>();
        }
        finally
        {
            AbpAspNetWebApiTestModule.ConfigureServicesAction = previousConfigureServicesAction;
        }

        app.UseAbpWebApi(config);

        config.Routes.MapHttpRoute(
            name: "DefaultApi",
            routeTemplate: "api/{controller}/{action}/{id}",
            defaults: new { id = RouteParameter.Optional }
        );

        var bootstrapper = (AbpOwinBootstrapper)app.Properties[AbpOwinBootstrapper.AppBuilderPropertyKey];
        var owinFunc = app.Build<Func<IDictionary<string, object>, Task>>();
        host.Init(owinFunc, config, bootstrapper);
        return host;
    }

    private sealed class TestHost : IDisposable
    {
        public HttpClient Client { get; private set; } = null!;
        public IServiceProvider ServiceProvider => _bootstrapper.ServiceProvider;
        public ClaimsPrincipal? Principal { get; set; }
        private HttpConfiguration? _config;
        private AbpOwinBootstrapper _bootstrapper = null!;

        public void Init(Func<IDictionary<string, object>, Task> owinFunc, HttpConfiguration config, AbpOwinBootstrapper bootstrapper)
        {
            _config = config;
            _bootstrapper = bootstrapper;
            Client = new HttpClient(new OwinTestMessageHandler(owinFunc));
        }

        public void Dispose()
        {
            Client.Dispose();
            _config?.Dispose();
            _bootstrapper.Dispose();
        }
    }

    private sealed class OwinTestMessageHandler : HttpMessageHandler
    {
        private readonly Func<IDictionary<string, object>, Task> _owinApp;

        public OwinTestMessageHandler(Func<IDictionary<string, object>, Task> owinApp)
        {
            _owinApp = owinApp;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var owinContext = new Microsoft.Owin.OwinContext();
            owinContext.Request.CallCancelled = cancellationToken;
            owinContext.Request.Protocol = "HTTP/1.1";
            owinContext.Request.Body = System.IO.Stream.Null;
            owinContext.Request.Method = request.Method.Method;
            owinContext.Request.Scheme = request.RequestUri.Scheme;
            owinContext.Request.Host = new Microsoft.Owin.HostString(request.RequestUri.Authority);
            owinContext.Request.Path = new Microsoft.Owin.PathString(request.RequestUri.AbsolutePath);
            if (!string.IsNullOrEmpty(request.RequestUri.Query))
            {
                owinContext.Request.QueryString = new Microsoft.Owin.QueryString(
                    request.RequestUri.Query.TrimStart('?'));
            }

            foreach (var header in request.Headers)
            {
                owinContext.Request.Headers.SetValues(header.Key, System.Linq.Enumerable.ToArray(header.Value));
            }

            if (request.Content != null)
            {
                var bytes = await request.Content.ReadAsByteArrayAsync();
                owinContext.Request.Body = new System.IO.MemoryStream(bytes);
                foreach (var header in request.Content.Headers)
                {
                    owinContext.Request.Headers.SetValues(header.Key, System.Linq.Enumerable.ToArray(header.Value));
                }
            }

            var responseStream = new System.IO.MemoryStream();
            owinContext.Response.Body = responseStream;

            await _owinApp(owinContext.Environment);

            responseStream.Position = 0;
            var response = new HttpResponseMessage((HttpStatusCode)owinContext.Response.StatusCode)
            {
                Content = new StreamContent(responseStream)
            };

            foreach (var header in owinContext.Response.Headers)
            {
                if (!response.Headers.TryAddWithoutValidation(header.Key, header.Value))
                {
                    response.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            return response;
        }
    }
}

public class TestController : AbpApiController
{
    public static IUnitOfWork? LastUnitOfWork { get; set; }

    [HttpPost]
    public IHttpActionResult AntiForgeryPost() => Ok(new { ok = true });

    [HttpPost]
    [DisableAbpAntiForgeryTokenValidation]
    public IHttpActionResult AntiForgeryDisabledPost() => Ok(new { ok = true });

    [HttpGet]
    [AbpApiAuthorize("Widgets.Read")]
    public IHttpActionResult Protected() => Ok(new { ok = true });

    [HttpPost]
    public IHttpActionResult Validate([FromBody] CreateWidgetInput input) => Ok(input);

    [HttpPost]
    public IHttpActionResult Extensible([FromBody] ExtensibleWidgetInput input)
    {
        return Ok(new
        {
            rank = input.GetProperty<int>("Rank"),
            note = input.GetProperty<string>("Note")
        });
    }

    [HttpPost]
    public IHttpActionResult ExtensibleRoundTrip([FromBody] ExtensibleWidgetInput input)
    {
        return Ok(input);
    }

    [HttpPost]
    [DisableValidation]
    public IHttpActionResult ValidateDisabled([FromBody] CreateWidgetInput input) => Ok(new { name = input?.Name });

    [HttpGet]
    public IHttpActionResult Boom() => throw new InvalidOperationException("Boom!");

    [HttpGet]
    public IHttpActionResult AuthorizationException() => throw new AbpAuthorizationException("denied");

    [HttpPost]
    [ResizeImage(100, 50, "image", Mode = ImageResizeMode.Crop)]
    public IHttpActionResult Resize([FromBody] byte[] image) => Ok(new { bytes = image });

    [HttpPost]
    [CompressImage("image")]
    public IHttpActionResult Compress([FromBody] byte[] image) => Ok(new { bytes = image });

    [HttpGet]
    [RequiresFeature("Test.Feature")]
    public IHttpActionResult FeatureProtected() => Ok(new { ok = true });

    [HttpGet]
    [RequiresFeature("Test.Feature.A", "Test.Feature.B")]
    public IHttpActionResult FeatureAny() => Ok(new { ok = true });

    [HttpGet]
    [RequiresFeature("Test.Feature.A", "Test.Feature.B", RequiresAll = true)]
    public IHttpActionResult FeatureAll() => Ok(new { ok = true });

    [HttpGet]
    public IHttpActionResult Uow() => Ok(new { hasActiveUow = UnitOfWorkManager.Current != null });

    [HttpGet]
    public IHttpActionResult UowProbe()
    {
        LastUnitOfWork = UnitOfWorkManager.Current;
        return Ok(new { hasActiveUow = LastUnitOfWork != null });
    }
}

[DisableConventionalRegistration]
public class FallbackPropertyController : AbpApiController
{
    [HttpGet]
    public IHttpActionResult Probe() => Ok(new { hasLazyServiceProvider = LazyServiceProvider != null });
}

[DisableConventionalRegistration]
public class FallbackConventionalAppService : ApplicationService
{
    public Task<string> GetAsync() =>
        Task.FromResult(LazyServiceProvider != null ? "injected" : "missing");
}

public class ScopedPropertyInjectionValue
{
}

[RequiresFeature("Test.ClassFeature")]
public class FeatureGatedController : AbpApiController
{
    [HttpGet]
    public IHttpActionResult Feature() => Ok(new { ok = true });
}

[RequiresGlobalFeature("Test.ApiGlobalClassFeature")]
public class GlobalFeatureGatedController : AbpApiController
{
    [HttpGet]
    public IHttpActionResult Feature() => Ok(new { ok = true });
}

public class CreateWidgetInput
{
    [Required]
    public string Name { get; set; } = string.Empty;
}

public class ExtensibleWidgetInput : Volo.Abp.ObjectExtending.ExtensibleObject
{
}

public class GetWidgetListInput
{
    public string? Filter { get; set; }
}

public class WidgetInput
{
    public string Name { get; set; } = string.Empty;
}

public class WidgetAppService : ApplicationService
{
    public Task<string[]> GetListAsync(GetWidgetListInput input)
    {
        if (string.Equals(input?.Filter, "empty", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Array.Empty<string>());
        }

        return Task.FromResult(new[] { "Alpha", "Beta" });
    }

    public Task<string> GetAsync(int id) => Task.FromResult($"Widget-{id}");

    public Task<string> CreateAsync(WidgetInput input) => Task.FromResult($"Created:{input.Name}");

    public Task<string> UpdateAsync(int id, WidgetInput input) =>
        Task.FromResult($"Updated:{id}:{input.Name}");

    public Task DeleteAsync(int id) => Task.CompletedTask;
}

[RemoteService(IsEnabled = false)]
public class DisabledWidgetAppService : ApplicationService
{
    public Task<string[]> GetListAsync() => Task.FromResult(new[] { "Hidden" });
}

public class CatalogItemAppService : ApplicationService
{
    public Task<string[]> GetListAsync() => Task.FromResult(new[] { "Catalog-A", "Catalog-B" });

    public Task<string> GetDownloadTokenAsync() => Task.FromResult("token");

    public Task<IRemoteStreamContent> GetListAsExcelFileAsync(CatalogExportInput input) =>
        Task.FromResult<IRemoteStreamContent>(
            new RemoteStreamContent(
                new MemoryStream(new byte[] { 1, 2, 3 }),
                "Catalog.xlsx",
                "application/vnd.test"
            )
        );

    public Task<string> GetAsync(int id) => Task.FromResult($"Catalog-{id}");
}

public class CatalogExportInput
{
    public string? DownloadToken { get; set; }
}

internal sealed class FakeFeatureChecker : IFeatureChecker
{
    private readonly HashSet<string> _enabled;

    public List<string> CheckedFeatures { get; } = new();

    public FakeFeatureChecker(params string[] enabled)
    {
        _enabled = new HashSet<string>(enabled, StringComparer.OrdinalIgnoreCase);
    }

    public Task<string?> GetOrNullAsync(string name)
    {
        CheckedFeatures.Add(name);
        return Task.FromResult<string?>(_enabled.Contains(name) ? "true" : null);
    }

    public Task<bool> IsEnabledAsync(string name)
    {
        CheckedFeatures.Add(name);
        return Task.FromResult(_enabled.Contains(name));
    }

    public Task<Dictionary<string, bool>> IsEnabledAsync(string[] names)
    {
        var result = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            CheckedFeatures.Add(name);
            result[name] = _enabled.Contains(name);
        }

        return Task.FromResult(result);
    }
}

internal sealed class RecordingAuditingStore : IAuditingStore
{
    private readonly List<AuditLogInfo> _logs = new();

    public IReadOnlyList<AuditLogInfo> Logs
    {
        get
        {
            lock (_logs)
            {
                return _logs.ToArray();
            }
        }
    }

    public Task SaveAsync(AuditLogInfo auditInfo)
    {
        lock (_logs)
        {
            _logs.Add(auditInfo);
        }

        return Task.CompletedTask;
    }
}

internal sealed class TestPermissionChecker : IPermissionChecker
{
    public HashSet<string> GrantedPermissions { get; } = new();

    public Task<bool> IsGrantedAsync(string name) => Task.FromResult(GrantedPermissions.Contains(name));

    public Task<bool> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string name) =>
        Task.FromResult(GrantedPermissions.Contains(name));

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(string[] names)
    {
        var result = new MultiplePermissionGrantResult();
        foreach (var name in names)
        {
            result.Result[name] = GrantedPermissions.Contains(name)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Prohibited;
        }
        return Task.FromResult(result);
    }

    public Task<MultiplePermissionGrantResult> IsGrantedAsync(ClaimsPrincipal? claimsPrincipal, string[] names) =>
        IsGrantedAsync(names);
}
