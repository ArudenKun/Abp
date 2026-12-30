using System;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.MultiTenancy;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class TenantResolutionTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateMultiTenancyApp(
        Action<IServiceCollection>? configureServices = null)
    {
        return TestAppHelper.Create(services =>
        {
            services.Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
            configureServices?.Invoke(services);
        });
    }

    [Fact]
    public async Task Should_Return_Null_When_No_Source_Is_Present()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();

        using (contextAccessor.Change(OwinTestHelper.CreateContext()))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Null(result.TenantIdOrName);
            Assert.Equal(
                new[]
                {
                    CurrentUserTenantResolveContributor.ContributorName,
                    HttpHeaderTenantResolveContributor.ContributorName,
                    HttpCookieTenantResolveContributor.ContributorName,
                    DomainTenantResolveContributor.ContributorName
                },
                result.AppliedResolvers);
        }
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_Header()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Equal("acme", result.TenantIdOrName);
            Assert.Contains(HttpHeaderTenantResolveContributor.ContributorName, result.AppliedResolvers);
            Assert.DoesNotContain(HttpCookieTenantResolveContributor.ContributorName, result.AppliedResolvers);
        }
    }

    [Fact]
    public async Task Header_Should_Have_Priority_Over_Cookie()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "from-header";
        owinContext.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultTenantIdResolveKey + "=from-cookie";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Equal("from-header", result.TenantIdOrName);
            Assert.Contains(HttpHeaderTenantResolveContributor.ContributorName, result.AppliedResolvers);
            Assert.DoesNotContain(HttpCookieTenantResolveContributor.ContributorName, result.AppliedResolvers);
        }
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_Cookie_When_Header_Is_Missing()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultTenantIdResolveKey + "=cookie-tenant";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Equal("cookie-tenant", result.TenantIdOrName);
            Assert.Contains(HttpHeaderTenantResolveContributor.ContributorName, result.AppliedResolvers);
            Assert.Contains(HttpCookieTenantResolveContributor.ContributorName, result.AppliedResolvers);
        }
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_Domain_Format()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp(services =>
        {
            services.Configure<AbpAspNetMultiTenancyOptions>(options =>
            {
                options.DomainFormat = "{0}.example.com;{TENANT}.example.org";
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext(host: "acme.example.com");

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Equal("acme", result.TenantIdOrName);
            Assert.Contains(DomainTenantResolveContributor.ContributorName, result.AppliedResolvers);
        }
    }

    [Fact]
    public async Task Should_Not_Resolve_Www_As_Tenant()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp(services =>
        {
            services.Configure<AbpAspNetMultiTenancyOptions>(options =>
            {
                options.DomainFormat = "{0}.example.com";
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext(host: "www.example.com");

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Null(result.TenantIdOrName);
        }
    }

    [Fact]
    public async Task Should_Respect_Custom_Resolve_Key()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp(services =>
        {
            services.Configure<AbpAspNetMultiTenancyOptions>(options =>
            {
                options.TenantIdResolveKey = "X-Tenant";
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "old-key";
        owinContext.Request.Headers["X-Tenant"] = "new-key";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Equal("new-key", result.TenantIdOrName);
        }
    }

    [Fact]
    public async Task Should_Ignore_Header_And_Cookie_When_Disabled()
    {
        HttpContext.Current = null;

        using var app = CreateMultiTenancyApp(services =>
        {
            services.Configure<AbpAspNetMultiTenancyOptions>(options =>
            {
                options.EnableHeaderResolution = false;
                options.EnableCookieResolution = false;
            });
        });
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "header-tenant";
        owinContext.Request.Headers["Cookie"] = AbpAspNetConsts.DefaultTenantIdResolveKey + "=cookie-tenant";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Null(result.TenantIdOrName);
        }
    }

    [Fact]
    public async Task Should_Not_Resolve_When_MultiTenancy_Is_Disabled()
    {
        HttpContext.Current = null;

        using var app = TestAppHelper.Create();
        app.Initialize();

        var contextAccessor = app.ServiceProvider.GetRequiredService<IOwinContextAccessor>();
        var tenantResolver = app.ServiceProvider.GetRequiredService<ITenantResolver>();
        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        using (contextAccessor.Change(owinContext))
        {
            var result = await tenantResolver.ResolveTenantIdOrNameAsync();

            Assert.Null(result.TenantIdOrName);
        }
    }
}
