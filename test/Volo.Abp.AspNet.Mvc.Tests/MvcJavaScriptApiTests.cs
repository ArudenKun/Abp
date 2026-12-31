using System.Linq;
using System.Threading.Tasks;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.Mvc.ApplicationConfigurations;
using Volo.Abp.AspNet.ProxyScripting;
using Volo.Abp.Settings;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class MvcJavaScriptApiTests
{
    [Fact]
    public async Task Application_Configuration_Script_Should_Include_Current_User_And_Client_Visible_Settings()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.AddSingleton<ISettingDefinitionProvider, TestSettingDefinitionProvider>();
        });

        var builder = host.Bootstrapper.ServiceProvider
            .GetRequiredService<AbpApplicationConfigurationScriptBuilder>();

        var configuration = await builder.BuildAsync();

        Assert.Equal("SampleApp", configuration.Application.Name);
        Assert.False(configuration.CurrentUser.IsAuthenticated);
        Assert.Equal("visible-value", configuration.Setting.Values["Test.VisibleSetting"]);
        Assert.False(configuration.Setting.Values.ContainsKey("Test.HiddenSetting"));

        var script = builder.BuildScript(configuration);
        Assert.Contains("abp.setApplicationConfiguration", script);
        Assert.Contains("Test.VisibleSetting", script);
        Assert.DoesNotContain("Test.HiddenSetting", script);
        Assert.Contains("\"isAuthenticated\":false", script);
    }

    [Fact]
    public async Task Application_Localization_Script_Should_Include_Languages_Culture_And_AbpUi_Strings()
    {
        using var host = MvcTestOwinHost.Create();

        var builder = host.Bootstrapper.ServiceProvider
            .GetRequiredService<AbpApplicationLocalizationScriptBuilder>();

        var localization = await builder.BuildAsync("tr");
        var script = builder.BuildScript(localization);

        Assert.Equal("tr", localization.CultureName);
        Assert.Contains(localization.Languages, language => language.CultureName == "fr");
        Assert.Contains("AbpUi", localization.Values.Keys);
        Assert.True(localization.Values["AbpUi"].ContainsKey("AreYouSure"));
        Assert.True(localization.Values["AbpUi"].ContainsKey("PagerInfo"));
        Assert.True(localization.Values["AbpUi"].ContainsKey("ProcessingWithThreeDot"));
        Assert.True(localization.Values["AbpUi"].ContainsKey("NoDataAvailableInDatatable"));
        Assert.True(localization.Values["AbpUi"].ContainsKey("DatatableActionDropdownDefaultText"));
        Assert.True(localization.Values["AbpUi"].ContainsKey("EntityActionsDisabledTooltip"));

        Assert.Contains("abp.localization.languages", script);
        Assert.Contains("abp.localization.values[\"AbpUi\"]", script);
        Assert.Contains("AreYouSure", script);
    }

    [Fact]
    public async Task Script_Controller_Action_Should_Return_JavaScript()
    {
        using var client = MvcTestClient.Create("AbpUi", "ApplicationConfigurationScript");

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(path: "/Abp/ApplicationConfigurationScript"));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("application/javascript", result.Response.ContentType);
        Assert.Contains("abp.setApplicationConfiguration", result.Response.BodyText);
    }

    [Fact]
    public async Task Service_Proxy_Script_Action_Should_Use_Registered_Providers()
    {
        using var client = MvcTestClient.Create(
            "AbpUi",
            "ServiceProxyScript",
            configureServices: services =>
                services.AddSingleton<IAbpClientProxyScriptProvider>(new FakeProxyScriptProvider())
        );

        var result = await client.InvokeAsync(OwinTestHelper.CreateContext(
            path: "/Abp/ServiceProxyScript",
            queryString: "name=app/book"
        ));

        Assert.Null(result.Exception);
        Assert.Equal(200, result.Response.StatusCode);
        Assert.Equal("application/javascript", result.Response.ContentType);
        Assert.Contains("// fake proxy app/book", result.Response.BodyText);
    }

    [Fact]
    public void Static_Registration_Should_Register_And_Remove_Abp_Ui_Route()
    {
        using (MvcTestOwinHost.Create())
        {
            Assert.Contains(
                RouteTable.Routes.OfType<Route>(),
                route => route.Url == "Abp/{action}"
            );
        }

        Assert.DoesNotContain(
            RouteTable.Routes.OfType<Route>(),
            route => route.Url == "Abp/{action}"
        );
    }

    private sealed class FakeProxyScriptProvider : IAbpClientProxyScriptProvider
    {
        public Task<string> GetScriptAsync(string? serviceName = null)
        {
            return Task.FromResult("// fake proxy " + (serviceName ?? "all"));
        }
    }

    private sealed class TestSettingDefinitionProvider : SettingDefinitionProvider
    {
        public override void Define(ISettingDefinitionContext context)
        {
            context.Add(new SettingDefinition(
                "Test.VisibleSetting",
                "visible-value",
                isVisibleToClients: true
            ));
            context.Add(new SettingDefinition(
                "Test.HiddenSetting",
                "hidden-value",
                isVisibleToClients: false
            ));
        }
    }
}
