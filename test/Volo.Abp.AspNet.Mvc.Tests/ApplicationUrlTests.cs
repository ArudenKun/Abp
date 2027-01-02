using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.MultiTenancy;
using Volo.Abp.UI.Navigation.Urls;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ApplicationUrlTests
{
    [Fact]
    public async Task Provider_Should_Resolve_Host_And_Tenant_Urls_And_Redirect_AllowList()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.Configure<AppUrlOptions>(options =>
            {
                options.Applications["MVC"].RootUrl = "https://{0}.example.com";
                options.Applications["MVC"].Urls["Reset"] = "Account/ResetPassword";
                options.RedirectAllowedUrls.Add("https://app.example.com");
                options.RedirectAllowedUrls.Add("https://*.allowed.example.com");
            });
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IAppUrlProvider>();
        var currentTenant = scope.ServiceProvider.GetRequiredService<ICurrentTenant>();

        Assert.Equal("https://example.com", await provider.GetUrlAsync("MVC"));
        Assert.Equal(
            "https://example.com/Account/ResetPassword",
            await provider.GetUrlAsync("MVC", "Reset")
        );

        var tenantId = Guid.NewGuid();
        using (currentTenant.Change(tenantId, "acme"))
        {
            Assert.Equal("https://acme.example.com", await provider.GetUrlAsync("MVC"));
            Assert.Equal(
                "https://acme.example.com/Account/ResetPassword",
                await provider.GetUrlAsync("MVC", "Reset")
            );
            Assert.Equal(
                "https://acme.example.com/Account/ResetPassword",
                await provider.NormalizeUrlAsync("https://{0}.example.com/Account/ResetPassword")
            );
        }

        Assert.True(await provider.IsRedirectAllowedUrlAsync("https://app.example.com/account"));
        Assert.True(await provider.IsRedirectAllowedUrlAsync("https://sub.allowed.example.com/account"));
        Assert.False(await provider.IsRedirectAllowedUrlAsync("http://app.example.com/account"));
        Assert.False(await provider.IsRedirectAllowedUrlAsync("https://evil.example.com/account"));
    }

    [Fact]
    public void Configuration_Should_Populate_AppUrlOptions()
    {
        using var host = MvcTestOwinHost.Create(configureServices: services =>
        {
            services.AddSingleton<IConfiguration>(
                new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["App:SelfUrl"] = "https://configured.example.com",
                        ["App:RedirectAllowedUrls"] = "https://one.example.com, https://two.example.com"
                    })
                    .Build()
            );
        });
        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AppUrlOptions>>().Value;

        Assert.Equal("https://configured.example.com", options.Applications["MVC"].RootUrl);
        Assert.Contains("https://one.example.com", options.RedirectAllowedUrls);
        Assert.Contains("https://two.example.com", options.RedirectAllowedUrls);
    }

    [Fact]
    public async Task Controller_Helper_Should_Prefer_Configured_App_Url()
    {
        const string routeName = "AppUrlTestConfiguredRoute";
        RouteTable.Routes.MapRoute(
            routeName,
            "{controller}/{action}/{id}",
            new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        try
        {
            using var client = MvcTestClient.Create(
                "MvcTest",
                "AppUrlProbe",
                configureServices: services =>
                    services.Configure<AppUrlOptions>(options =>
                        options.Applications["MVC"].RootUrl = "https://public.example.com/"
                    )
            );

            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

            Assert.Equal(200, result.Response.StatusCode);
            Assert.Equal(
                "https://public.example.com/MvcTest/Simple",
                result.Response.BodyText
            );
        }
        finally
        {
            RemoveRoute(routeName);
        }
    }

    [Fact]
    public async Task Controller_Helper_Should_Fall_Back_To_Current_Request_Url()
    {
        const string routeName = "AppUrlTestFallbackRoute";
        RouteTable.Routes.MapRoute(
            routeName,
            "{controller}/{action}/{id}",
            new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        try
        {
            using var client = MvcTestClient.Create("MvcTest", "AppUrlProbe");

            var result = await client.InvokeAsync(OwinTestHelper.CreateContext(method: "GET"));

            Assert.Equal(200, result.Response.StatusCode);
            Assert.Equal("http://localhost/MvcTest/Simple", result.Response.BodyText);
        }
        finally
        {
            RemoveRoute(routeName);
        }
    }

    private static void RemoveRoute(string routeName)
    {
        var route = RouteTable.Routes[routeName];
        if (route != null)
        {
            RouteTable.Routes.Remove(route);
        }
    }
}
