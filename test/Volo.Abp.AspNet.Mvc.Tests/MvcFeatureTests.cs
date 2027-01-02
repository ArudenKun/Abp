using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Newtonsoft.Json.Linq;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcFeatureTests
{
    private static MvcTestClient CreateClient(
        string action,
        FakeFeatureChecker featureChecker,
        string controller = "MvcTest")
    {
        return MvcTestClient.Create(
            controller,
            action,
            configureServices: services =>
                services.Replace(ServiceDescriptor.Singleton<IFeatureChecker>(featureChecker))
        );
    }

    [Fact]
    public async Task Feature_Action_Should_Return_403_When_Feature_Is_Disabled()
    {
        var checker = new FakeFeatureChecker();
        using var client = CreateClient("FeatureProtected", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(403, result.Response.StatusCode);
        Assert.False(client.State.ActionExecuted);
        Assert.Contains("Test.Feature", checker.CheckedFeatures);
        Assert.NotNull(JObject.Parse(result.Response.BodyText)["error"]);
    }

    [Fact]
    public async Task Feature_Action_Should_Execute_When_Feature_Is_Enabled()
    {
        var checker = new FakeFeatureChecker("Test.Feature");
        using var client = CreateClient("FeatureProtected", checker);

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.True(result.Response.StatusCode == 200, result.Response.BodyText);
        Assert.True(client.State.ActionExecuted);
        Assert.True((bool?)JObject.Parse(result.Response.BodyText)["ok"]);
    }

    [Fact]
    public async Task Multiple_Features_Should_Default_To_Any_Unless_RequiresAll_Is_Set()
    {
        var checker = new FakeFeatureChecker("Test.Feature.A");
        using var anyClient = CreateClient("FeatureAny", checker);
        using var allClient = CreateClient("FeatureAll", checker);

        var anyResult = await anyClient.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));
        var allResult = await allClient.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(200, anyResult.Response.StatusCode);
        Assert.True(anyClient.State.ActionExecuted);
        Assert.Equal(403, allResult.Response.StatusCode);
        Assert.False(allClient.State.ActionExecuted);
        Assert.Contains("Test.Feature.A", checker.CheckedFeatures);
        Assert.Contains("Test.Feature.B", checker.CheckedFeatures);
    }

    [Fact]
    public async Task Class_Level_Feature_Should_Be_Enforced()
    {
        var disabledChecker = new FakeFeatureChecker();
        using var disabledClient = CreateClient("Feature", disabledChecker, "FeatureGated");

        var disabledResult = await disabledClient.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(403, disabledResult.Response.StatusCode);
        Assert.False(disabledClient.State.ActionExecuted);

        var enabledChecker = new FakeFeatureChecker("Test.ClassFeature");
        using var enabledClient = CreateClient("Feature", enabledChecker, "FeatureGated");
        var enabledResult = await enabledClient.InvokeAsync(OwinTestHelper.CreateContext(
            method: "GET",
            user: TestPrincipals.CreateAuthenticated()
        ));

        Assert.Equal(200, enabledResult.Response.StatusCode);
        Assert.True(enabledClient.State.ActionExecuted);
    }

    [Fact]
    public async Task Global_Feature_Class_Should_Return_404_When_Disabled()
    {
        GlobalFeatureManager.Instance.Disable("Test.GlobalClassFeature");

        try
        {
            var checker = new FakeFeatureChecker();
            using var client = CreateClient("Feature", checker, "GlobalFeatureGated");

            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
                method: "GET",
                user: TestPrincipals.CreateAuthenticated()
            ));

            Assert.Equal(404, result.Response.StatusCode);
            Assert.False(client.State.ActionExecuted);
        }
        finally
        {
            GlobalFeatureManager.Instance.Disable("Test.GlobalClassFeature");
        }
    }

    [Fact]
    public async Task Global_Feature_Class_Should_Allow_Action_When_Enabled()
    {
        GlobalFeatureManager.Instance.Enable("Test.GlobalClassFeature");

        try
        {
            var checker = new FakeFeatureChecker();
            using var client = CreateClient("Feature", checker, "GlobalFeatureGated");

            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
                method: "GET",
                user: TestPrincipals.CreateAuthenticated()
            ));

            Assert.True(result.Response.StatusCode == 200, result.Response.BodyText);
            Assert.True(client.State.ActionExecuted);
        }
        finally
        {
            GlobalFeatureManager.Instance.Disable("Test.GlobalClassFeature");
        }
    }
}
