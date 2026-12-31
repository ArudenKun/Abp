using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Volo.Abp.ObjectExtending;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcObjectExtensionTests
{
    [Fact]
    public async Task Model_Binder_Should_Bind_And_Convert_ExtraProperties_From_Request()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleTestInput, int>("Rank");
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleTestInput, string>("Note");

        using var client = MvcTestClient.Create("MvcTest", "Extensible");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.ExtraProperties[Rank]=7&input.ExtraProperties[Note]=hello"
        ));

        Assert.Null(result.Exception);
        Assert.True(result.Response.StatusCode == 200, result.Response.StatusCode + ": " + result.Response.BodyText);
        var json = JObject.Parse(result.Response.BodyText);
        Assert.Equal(7, (int?)json["rank"]);
        Assert.Equal("hello", (string?)json["note"]);
    }

    [Fact]
    public async Task Validation_Should_Run_Validators_Defined_For_Extension_Properties()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<ExtensibleValidationInput, string>(
            "RequiredCode",
            property => property.Attributes.Add(new RequiredAttribute())
        );

        using var client = MvcTestClient.Create("MvcTest", "ExtensibleValidation");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "POST",
            queryString: "input.ExtraProperties[Rank]=7"
        ));

        Assert.Null(result.Exception);
        Assert.True(result.Response.StatusCode == 400, result.Response.StatusCode + ": " + result.Response.BodyText);
        Assert.False(client.State.ActionExecuted);
    }
}
