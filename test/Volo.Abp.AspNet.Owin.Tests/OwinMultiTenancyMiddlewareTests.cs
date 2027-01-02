using System;
using System.Threading.Tasks;
using System.Web;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.MultiTenancy;
using Volo.Abp.MultiTenancy.ConfigurationStore;
using Xunit;

namespace Volo.Abp.AspNet.Owin.Tests;

public class OwinMultiTenancyMiddlewareTests
{
    private static readonly Guid AcmeTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public OwinMultiTenancyMiddlewareTests()
    {
        HttpContext.Current = null;
    }

    private static void ConfigureMultiTenancy(IServiceCollection services)
    {
        services.Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
        services.Configure<AbpDefaultTenantStoreOptions>(options =>
        {
            options.Tenants = new[]
            {
                new TenantConfiguration(AcmeTenantId, "acme")
                {
                    NormalizedName = "ACME"
                }
            };
        });
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_Request_Header_And_Change_Current_Tenant()
    {
        Guid? observedTenantId = null;
        string? observedTenantName = null;
        string? resolvedTenantIdOrName = null;

        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configurePipeline: app => app.Run(context =>
            {
                var requestServices = context.GetAbpRequestServices();
                var currentTenant = requestServices.GetRequiredService<ICurrentTenant>();
                observedTenantId = currentTenant.Id;
                observedTenantName = currentTenant.Name;
                resolvedTenantIdOrName = requestServices
                    .GetRequiredService<ITenantResolveResultAccessor>()
                    .Result?.TenantIdOrName;
                return Task.CompletedTask;
            })
        );

        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        await host.InvokeAsync(owinContext);

        Assert.Equal(AcmeTenantId, observedTenantId);
        Assert.Equal("acme", observedTenantName);
        Assert.Equal("acme", resolvedTenantIdOrName);

        using var scope = host.Bootstrapper.ServiceProvider.CreateScope();
        Assert.Null(scope.ServiceProvider.GetRequiredService<ICurrentTenant>().Id);
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_QueryString_And_Change_Current_Tenant()
    {
        Guid? observedTenantId = null;

        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configurePipeline: app => app.Run(context =>
            {
                observedTenantId = context.GetAbpRequestServices()
                    .GetRequiredService<ICurrentTenant>()
                    .Id;
                return Task.CompletedTask;
            })
        );

        var owinContext = OwinTestHelper.CreateContext(
            queryString: AbpAspNetConsts.DefaultTenantIdResolveKey + "=acme"
        );

        await host.InvokeAsync(owinContext);

        Assert.Equal(AcmeTenantId, observedTenantId);
    }

    [Fact]
    public async Task Should_Resolve_Tenant_From_Route_And_Change_Current_Tenant()
    {
        Guid? observedTenantId = null;

        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configurePipeline: app => app.Run(context =>
            {
                observedTenantId = context.GetAbpRequestServices()
                    .GetRequiredService<ICurrentTenant>()
                    .Id;
                return Task.CompletedTask;
            })
        );

        var owinContext = OwinTestHelper.CreateContext();
        var routeData = new RouteData();
        routeData.Values[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";
        owinContext.Environment["System.Web.Routing.RouteData"] = routeData;

        await host.InvokeAsync(owinContext);

        Assert.Equal(AcmeTenantId, observedTenantId);
    }

    [Fact]
    public async Task Should_Not_Resolve_Tenant_When_Middleware_Is_Disabled()
    {
        Guid? observedTenantId = AcmeTenantId;

        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configureOwinOptions: options => options.EnableMultiTenancy = false,
            configurePipeline: app => app.Run(context =>
            {
                observedTenantId = context.GetAbpRequestServices()
                    .GetRequiredService<ICurrentTenant>()
                    .Id;
                return Task.CompletedTask;
            })
        );

        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        await host.InvokeAsync(owinContext);

        Assert.Null(observedTenantId);
    }

    [Fact]
    public async Task Should_Not_Resolve_Tenant_When_MultiTenancy_Is_Globally_Disabled()
    {
        Guid? observedTenantId = AcmeTenantId;

        using var host = OwinTestHost.Create(
            configurePipeline: app => app.Run(context =>
            {
                observedTenantId = context.GetAbpRequestServices()
                    .GetRequiredService<ICurrentTenant>()
                    .Id;
                return Task.CompletedTask;
            })
        );

        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

        await host.InvokeAsync(owinContext);

        Assert.Null(observedTenantId);
    }

    [Fact]
    public async Task Should_Throw_When_Tenant_Is_Not_Found()
    {
        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configurePipeline: app => app.Run(_ => Task.CompletedTask)
        );

        var owinContext = OwinTestHelper.CreateContext();
        owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "missing";

        var exception = await Assert.ThrowsAsync<BusinessException>(() => host.InvokeAsync(owinContext));

        Assert.Equal("Volo.AbpIo.MultiTenancy:010001", exception.Code);
    }

    [Fact]
    public async Task Should_Restore_Outer_Current_Tenant_After_Request()
    {
        Guid? observedTenantId = null;

        using var host = OwinTestHost.Create(
            configureServices: ConfigureMultiTenancy,
            configurePipeline: app => app.Run(context =>
            {
                observedTenantId = context.GetAbpRequestServices()
                    .GetRequiredService<ICurrentTenant>()
                    .Id;
                return Task.CompletedTask;
            })
        );

        var currentTenant = host.Bootstrapper.ServiceProvider.GetRequiredService<ICurrentTenant>();
        var outerTenantId = Guid.NewGuid();

        using (currentTenant.Change(outerTenantId, "outer"))
        {
            var owinContext = OwinTestHelper.CreateContext();
            owinContext.Request.Headers[AbpAspNetConsts.DefaultTenantIdResolveKey] = "acme";

            await host.InvokeAsync(owinContext);

            Assert.Equal(AcmeTenantId, observedTenantId);
            Assert.Equal(outerTenantId, currentTenant.Id);
            Assert.Equal("outer", currentTenant.Name);
        }

        Assert.Null(currentTenant.Id);
    }
}
