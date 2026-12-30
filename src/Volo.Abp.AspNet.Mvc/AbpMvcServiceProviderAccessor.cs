using System;
using System.Collections.Generic;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Mvc;

/// <summary>
/// Resolves the service provider for the current MVC request.
/// Uses the OWIN request scope when available and falls back to the root application service provider.
/// </summary>
public class AbpMvcServiceProviderAccessor
{
    public virtual IServiceProvider RootServiceProvider { get; }

    protected IOwinContextAccessor OwinContextAccessor { get; }

    public AbpMvcServiceProviderAccessor(
        IRootServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        RootServiceProvider = rootServiceProvider;
        OwinContextAccessor = owinContextAccessor;
    }

    public virtual IServiceProvider GetServiceProvider(HttpContextBase? httpContext)
    {
        if (httpContext != null)
        {
            if (httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment &&
                environment.TryGetValue(AbpAspNetConsts.RequestServicesKey, out var value) &&
                value is IServiceProvider servicesFromItems)
            {
                return servicesFromItems;
            }
        }

        var owinContext = OwinContextAccessor.Context;
        if (owinContext != null)
        {
            var services = owinContext.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
            if (services != null)
            {
                return services;
            }
        }

        return RootServiceProvider;
    }

    public virtual IOwinContext? GetOwinContext(HttpContextBase? httpContext)
    {
        if (httpContext != null)
        {
            if (httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment)
            {
                return new OwinContext(environment);
            }
        }

        return OwinContextAccessor.Context;
    }

    public virtual T GetRequiredService<T>(HttpContextBase? httpContext)
        where T : notnull
    {
        return GetServiceProvider(httpContext).GetRequiredService<T>();
    }

    public virtual object GetRequiredService(Type serviceType, HttpContextBase? httpContext)
    {
        return GetServiceProvider(httpContext).GetRequiredService(serviceType);
    }
}
