using System.Linq;
using Autofac;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.AspNet.Auditing;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.MultiTenancy;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.AspNet.WebClientInfo;
using Volo.Abp.Auditing;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Json;
using Volo.Abp.Json.Newtonsoft;
using Volo.Abp.MultiTenancy;
using Volo.Abp.AspNet.Threading;
using Volo.Abp.Security.Claims;
using Volo.Abp.Threading;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class ModuleRegistrationTests
{
    [Fact]
    public void Module_Should_Use_Autofac_By_Default()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetTestModule>();
        app.Initialize();

        Assert.Contains(app.Modules, module => module.Type == typeof(AbpAutofacModule));
        Assert.IsType<AbpAutofacServiceProviderFactory>(
            app.ServiceProvider.GetRequiredService<IServiceProviderFactory<ContainerBuilder>>()
        );
    }

    [Fact]
    public void Explicit_UseAutofac_Should_Remain_Supported()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetTestModule>(options => options.UseAutofac());
        app.Initialize();

        Assert.IsType<AbpAutofacServiceProviderFactory>(
            app.ServiceProvider.GetRequiredService<IServiceProviderFactory<ContainerBuilder>>()
        );
    }

    [Fact]
    public void Module_Should_Initialize_And_Replace_Default_Services()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var services = app.ServiceProvider;

        Assert.IsType<OwinContextAccessor>(services.GetRequiredService<IOwinContextAccessor>());
        Assert.IsType<OwinClientScopeServiceProviderAccessor>(services.GetRequiredService<IClientScopeServiceProviderAccessor>());
        Assert.IsType<OwinCurrentPrincipalAccessor>(services.GetRequiredService<ICurrentPrincipalAccessor>());
        Assert.IsType<OwinWebClientInfoProvider>(services.GetRequiredService<IWebClientInfoProvider>());
        Assert.IsType<OwinCancellationTokenProvider>(services.GetRequiredService<ICancellationTokenProvider>());
        Assert.IsType<DefaultExceptionToErrorInfoConverter>(services.GetRequiredService<IExceptionToErrorInfoConverter>());
        Assert.IsType<DefaultHttpExceptionStatusCodeFinder>(services.GetRequiredService<IHttpExceptionStatusCodeFinder>());
        Assert.IsType<LegacyErrorInfoConverter>(services.GetRequiredService<ILegacyErrorInfoConverter>());
        Assert.IsType<AbpNewtonsoftJsonSerializer>(services.GetRequiredService<IJsonSerializer>());
    }

    [Fact]
    public void Default_Options_Should_Use_Modern_Behavior()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var options = app.ServiceProvider.GetRequiredService<IOptions<AbpAspNetOptions>>().Value;
        Assert.False(options.UseLegacyAjaxResponse);

        var clientInfoOptions = app.ServiceProvider.GetRequiredService<IOptions<AbpAspNetClientInfoOptions>>().Value;
        Assert.False(clientInfoOptions.UseXForwardedForHeader);
        Assert.True(clientInfoOptions.EnableSystemWebFallback);

        var multiTenancyOptions = app.ServiceProvider.GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>().Value;
        Assert.Equal(AbpAspNetConsts.DefaultTenantIdResolveKey, multiTenancyOptions.TenantIdResolveKey);
        Assert.Equal("__tenant", multiTenancyOptions.TenantIdResolveKey);
        Assert.True(multiTenancyOptions.EnableQueryStringResolution);
        Assert.True(multiTenancyOptions.EnableRouteResolution);
        Assert.True(multiTenancyOptions.EnableHeaderResolution);
        Assert.True(multiTenancyOptions.EnableCookieResolution);
        Assert.True(multiTenancyOptions.EnableDomainResolution);
        Assert.Null(multiTenancyOptions.DomainFormat);

        var localizationOptions = app.ServiceProvider.GetRequiredService<IOptions<AbpAspNetLocalizationOptions>>().Value;
        Assert.Equal(AbpAspNetConsts.DefaultCultureNameKey, localizationOptions.CultureName);
        Assert.True(localizationOptions.EnableQueryString);
        Assert.True(localizationOptions.EnableHeader);
        Assert.True(localizationOptions.EnableCookie);
        Assert.True(localizationOptions.EnableBrowserLanguage);
        Assert.True(localizationOptions.EnableDefaultLanguageSetting);
        Assert.Equal(AbpAspNetConsts.DefaultFallbackCulture, localizationOptions.FallbackCulture);
    }

    [Fact]
    public void Web_Tenant_Resolvers_Should_Be_Appended_After_CurrentUser_Resolver()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var options = app.ServiceProvider.GetRequiredService<IOptions<AbpTenantResolveOptions>>().Value;

        Assert.Collection(
            options.TenantResolvers,
            resolver => Assert.IsType<CurrentUserTenantResolveContributor>(resolver),
            resolver => Assert.IsType<QueryStringTenantResolveContributor>(resolver),
            resolver => Assert.IsType<RouteTenantResolveContributor>(resolver),
            resolver => Assert.IsType<HttpHeaderTenantResolveContributor>(resolver),
            resolver => Assert.IsType<HttpCookieTenantResolveContributor>(resolver),
            resolver => Assert.IsType<DomainTenantResolveContributor>(resolver)
        );
    }

    [Fact]
    public void Owin_Audit_Contributor_Should_Be_Registered()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var options = app.ServiceProvider.GetRequiredService<IOptions<AbpAuditingOptions>>().Value;
        Assert.Single(options.Contributors.OfType<OwinAuditLogContributor>());
    }
}
