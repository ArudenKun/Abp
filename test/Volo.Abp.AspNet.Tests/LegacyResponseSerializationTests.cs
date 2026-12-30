using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.Models;
using Volo.Abp.Http;
using Volo.Abp.Json;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class LegacyResponseSerializationTests
{
    [Fact]
    public void AjaxResponse_Should_Serialize_With_Legacy_Envelope()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var serializer = app.ServiceProvider.GetRequiredService<IJsonSerializer>();
        var json = serializer.Serialize(new AjaxResponse(new { Name = "test" }));
        var obj = JObject.Parse(json);

        Assert.True((bool)obj["__abp"]!);
        Assert.True((bool)obj["success"]!);
        Assert.False((bool)obj["unAuthorizedRequest"]!);
        Assert.Equal("test", (string)obj["result"]!["name"]!);
        Assert.Equal(JTokenType.Null, obj["error"]!.Type);
        Assert.Equal(JTokenType.Null, obj["targetUrl"]!.Type);
    }

    [Fact]
    public void AjaxResponse_Error_Should_Serialize_Like_Legacy_Abp()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var serializer = app.ServiceProvider.GetRequiredService<IJsonSerializer>();
        var errorInfo = new ErrorInfo("Something failed", "Details")
        {
            Code = 42,
            ValidationErrors = new[]
            {
                new ValidationErrorInfo("Name is required", new[] { "name" })
            }
        };
        var json = serializer.Serialize(new AjaxResponse(errorInfo, unAuthorizedRequest: true));
        var obj = JObject.Parse(json);

        Assert.True((bool)obj["__abp"]!);
        Assert.False((bool)obj["success"]!);
        Assert.True((bool)obj["unAuthorizedRequest"]!);
        Assert.Equal(JTokenType.Null, obj["result"]!.Type);
        Assert.Equal(42, (int)obj["error"]!["code"]!);
        Assert.Equal("Something failed", (string)obj["error"]!["message"]!);
        Assert.Equal("Details", (string)obj["error"]!["details"]!);
        Assert.Equal("Name is required", (string)obj["error"]!["validationErrors"]![0]!["message"]!);
        Assert.Equal("name", (string)obj["error"]!["validationErrors"]![0]!["members"]![0]!);
    }

    [Fact]
    public void Basic_ErrorInfo_Should_Keep_Null_Details_And_ValidationErrors()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var serializer = app.ServiceProvider.GetRequiredService<IJsonSerializer>();
        var json = serializer.Serialize(new AjaxResponse(new ErrorInfo("Something failed")));
        var obj = JObject.Parse(json);

        Assert.Equal("Something failed", (string)obj["error"]!["message"]!);
        Assert.Equal(JTokenType.Null, obj["error"]!["details"]!.Type);
        Assert.Equal(JTokenType.Null, obj["error"]!["validationErrors"]!.Type);
    }

    [Fact]
    public void Generic_AjaxResponse_Should_Serialize_Typed_Result()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var serializer = app.ServiceProvider.GetRequiredService<IJsonSerializer>();
        var json = serializer.Serialize(new AjaxResponse<string>("hello"));
        var obj = JObject.Parse(json);

        Assert.True((bool)obj["__abp"]!);
        Assert.True((bool)obj["success"]!);
        Assert.Equal("hello", (string)obj["result"]!);
    }

    [Fact]
    public void RemoteServiceErrorResponse_Should_Serialize_With_Modern_Shape()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var serializer = app.ServiceProvider.GetRequiredService<IJsonSerializer>();
        var errorResponse = new RemoteServiceErrorResponse(new RemoteServiceErrorInfo(
            "Message",
            "Details",
            "APP:CODE"
        )
        {
            ValidationErrors = new[]
            {
                new RemoteServiceValidationErrorInfo("Invalid", new[] { "name" })
            }
        });

        var json = serializer.Serialize(errorResponse);
        var obj = JObject.Parse(json);

        Assert.False(obj.ContainsKey("__abp"));
        Assert.False(obj.ContainsKey("success"));
        Assert.Equal("APP:CODE", (string)obj["error"]!["code"]!);
        Assert.Equal("Message", (string)obj["error"]!["message"]!);
        Assert.Equal("Details", (string)obj["error"]!["details"]!);
        Assert.Equal("Invalid", (string)obj["error"]!["validationErrors"]![0]!["message"]!);
        Assert.Equal("name", (string)obj["error"]!["validationErrors"]![0]!["members"]![0]!);
    }
}
