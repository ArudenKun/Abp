using System;
using System.Text;
using System.Web.Mvc;
using System.Web.Routing;
using Moq;
using Newtonsoft.Json.Linq;
using Volo.Abp.AspNet.Mvc.Results;
using Volo.Abp.Json;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcJsonResultTests
{
    private sealed class StubController : Controller
    {
    }

    private static ControllerContext CreateContext(
        string method,
        out FakeResponseState responseState,
        Action<System.Web.HttpContextBase>? configureHttpContext = null)
    {
        var owinContext = OwinTestHelper.CreateContext(method: method);
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out responseState);
        configureHttpContext?.Invoke(httpContext);
        return new ControllerContext(httpContext, new RouteData(), new StubController());
    }

    [Fact]
    public void Defaults_Should_Use_CamelCase_And_Deny_Get()
    {
        var result = new AbpJsonResult(new { Name = "Alice" });

        Assert.True(result.CamelCase);
        Assert.False(result.Indented);
        Assert.Equal(JsonRequestBehavior.DenyGet, result.JsonRequestBehavior);
        Assert.Null(result.Serializer);
    }

    [Fact]
    public void ExecuteResult_Should_Throw_On_Get_When_Behavior_Is_DenyGet()
    {
        var result = new AbpJsonResult(new { name = "Alice" });
        var context = CreateContext("GET", out _);

        Assert.Throws<InvalidOperationException>(() => result.ExecuteResult(context));
    }

    [Fact]
    public void ExecuteResult_Should_Allow_Get_When_Behavior_Is_AllowGet()
    {
        var result = new AbpJsonResult(new { name = "Alice" })
        {
            JsonRequestBehavior = JsonRequestBehavior.AllowGet
        };
        var context = CreateContext("GET", out var response);

        result.ExecuteResult(context);

        Assert.Equal("application/json", response.ContentType);
        Assert.Equal("Alice", (string?)JObject.Parse(response.BodyText)["name"]);
    }

    [Fact]
    public void ExecuteResult_Should_Allow_Get_When_Ignore_Flag_Is_Set_In_Items()
    {
        var result = new AbpJsonResult(new { name = "Alice" });
        var context = CreateContext("GET", out var response, httpContext =>
        {
            httpContext.Items["IgnoreJsonRequestBehaviorDenyGet"] = "true";
        });

        result.ExecuteResult(context);

        Assert.Equal("Alice", (string?)JObject.Parse(response.BodyText)["name"]);
    }

    [Fact]
    public void ExecuteResult_Should_Write_CamelCase_Json_Using_Fallback_Serializer()
    {
        var result = new AbpJsonResult(new { Name = "Alice", Age = 30 });
        var context = CreateContext("POST", out var response);

        result.ExecuteResult(context);

        Assert.Equal("application/json", response.ContentType);
        var json = JObject.Parse(response.BodyText);
        Assert.Equal("Alice", (string?)json["name"]);
        Assert.Equal(30, (int?)json["age"]);
    }

    [Fact]
    public void ExecuteResult_Should_Respect_CamelCase_And_Indented_With_Fallback_Serializer()
    {
        var result = new AbpJsonResult(new { PascalName = "value" })
        {
            CamelCase = false,
            Indented = true
        };
        var context = CreateContext("POST", out var response);

        result.ExecuteResult(context);

        Assert.Contains("\"PascalName\"", response.BodyText);
        Assert.Contains(Environment.NewLine, response.BodyText);
    }

    [Fact]
    public void ExecuteResult_Should_Use_Configured_Serializer_And_Custom_Response_Settings()
    {
        var serializer = new Mock<IJsonSerializer>();
        serializer
            .Setup(s => s.Serialize(It.IsAny<object>(), true, false))
            .Returns("{\"serialized\":true}");

        var encoding = Encoding.UTF8;
        var result = new AbpJsonResult(new { value = 1 })
        {
            Serializer = serializer.Object,
            ContentType = "application/json; charset=utf-8",
            ContentEncoding = encoding
        };
        var context = CreateContext("POST", out var response);

        result.ExecuteResult(context);

        Assert.Equal("application/json; charset=utf-8", response.ContentType);
        Assert.Same(encoding, response.ContentEncoding);
        Assert.Equal("{\"serialized\":true}", response.BodyText);
        serializer.Verify(s => s.Serialize(It.IsAny<object>(), true, false), Times.Once);
    }

    [Fact]
    public void ExecuteResult_Should_Not_Write_Body_When_Data_Is_Null()
    {
        var result = new AbpJsonResult();
        var context = CreateContext("POST", out var response);

        result.ExecuteResult(context);

        Assert.Equal("application/json", response.ContentType);
        Assert.Equal(string.Empty, response.BodyText);
    }
}
