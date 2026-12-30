using System;
using System.Net.Http;
using System.Web.Http.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.WebApi;

/// <summary>
/// Resolves the <see cref="IServiceProvider"/> and <see cref="IOwinContext"/> for the current
/// Web API 2 request, using the OWIN request scope when available.
/// </summary>
public class AbpWebApiServiceProviderAccessor
{
    public const string OwinContextPropertyKey = "MS_OwinContext";
    public const string RequestServicesPropertyKey = "abp.WebApiRequestServices";

    public virtual IServiceProvider RootServiceProvider { get; }

    protected IOwinContextAccessor OwinContextAccessor { get; }

    public AbpWebApiServiceProviderAccessor(
        IRootServiceProvider rootServiceProvider,
        IOwinContextAccessor owinContextAccessor)
    {
        RootServiceProvider = rootServiceProvider;
        OwinContextAccessor = owinContextAccessor;
    }

    public virtual IOwinContext? GetOwinContext(HttpRequestMessage? request)
    {
        if (request != null &&
            request.Properties.TryGetValue(OwinContextPropertyKey, out var value) &&
            value is IOwinContext owinContext)
        {
            return owinContext;
        }

        return OwinContextAccessor.Context;
    }

    public virtual IServiceProvider GetServiceProvider(HttpRequestMessage? request)
    {
        if (request != null &&
            request.Properties.TryGetValue(RequestServicesPropertyKey, out var scopedValue) &&
            scopedValue is IServiceProvider scopedProvider)
        {
            return scopedProvider;
        }

        var owinContext = GetOwinContext(request);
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

    public virtual IServiceProvider GetServiceProvider(HttpActionContext actionContext)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        return GetServiceProvider(actionContext.Request);
    }

    public virtual T GetRequiredService<T>(HttpRequestMessage? request)
        where T : notnull
    {
        return GetServiceProvider(request).GetRequiredService<T>();
    }
}
