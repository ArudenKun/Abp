using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Mvc.UI.Alerts;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class AlertsTests
{
    [Fact]
    public void AlertList_Should_Support_Modern_Convenience_Methods()
    {
        var alerts = new AlertList();

        alerts.Success("Saved", "Title");
        alerts.Info("Information");
        alerts.Warning("Careful", dismissible: false);
        alerts.Danger("Failed", "Error");
        alerts.Add(AlertType.Primary, "Primary", "Heading", dismissible: false);

        Assert.Equal(5, alerts.Count);
        Assert.Equal(AlertType.Success, alerts[0].Type);
        Assert.Equal("Saved", alerts[0].Text);
        Assert.Equal("Title", alerts[0].Title);
        Assert.True(alerts[0].Dismissible);

        Assert.Equal(AlertType.Warning, alerts[2].Type);
        Assert.False(alerts[2].Dismissible);

        Assert.Equal(AlertType.Primary, alerts[4].Type);
        Assert.Equal("Heading", alerts[4].Title);
        Assert.False(alerts[4].Dismissible);
    }

    [Theory]
    [InlineData(AlertType.Default, "alert-secondary")]
    [InlineData(AlertType.Primary, "alert-primary")]
    [InlineData(AlertType.Secondary, "alert-secondary")]
    [InlineData(AlertType.Success, "alert-success")]
    [InlineData(AlertType.Danger, "alert-danger")]
    [InlineData(AlertType.Warning, "alert-warning")]
    [InlineData(AlertType.Info, "alert-info")]
    [InlineData(AlertType.Light, "alert-light")]
    [InlineData(AlertType.Dark, "alert-dark")]
    public void AlertType_Should_Map_To_Bootstrap_Class(AlertType type, string expectedClass)
    {
        Assert.Equal(expectedClass, type.ToBootstrapClass());
    }

    [Fact]
    public void AlertManager_Should_Be_Scoped_Per_Request()
    {
        using var host = MvcTestOwinHost.Create();

        using var scope1 = host.Bootstrapper.ServiceProvider.CreateScope();
        using var scope2 = host.Bootstrapper.ServiceProvider.CreateScope();

        var manager1 = scope1.ServiceProvider.GetRequiredService<IAlertManager>();
        var manager1Again = scope1.ServiceProvider.GetRequiredService<IAlertManager>();
        var manager2 = scope2.ServiceProvider.GetRequiredService<IAlertManager>();

        Assert.Same(manager1, manager1Again);
        Assert.NotSame(manager1, manager2);

        manager1.Alerts.Info("request 1");
        Assert.Single(manager1.Alerts);
        Assert.Empty(manager2.Alerts);
    }

    [Fact]
    public async Task AbpController_Alerts_Should_Use_Request_AlertManager()
    {
        using var client = MvcTestClient.Create("MvcTest", "AlertsProbe");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "POST"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("2", result.Response.BodyText.Trim());
        Assert.True(client.State.ActionExecuted);
    }
}
