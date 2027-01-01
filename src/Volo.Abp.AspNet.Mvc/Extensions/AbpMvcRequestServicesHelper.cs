using System;
using System.Collections;
using System.Collections.Generic;
using System.Web;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.Extensions;

internal static class AbpMvcRequestServicesHelper
{
    public static IServiceProvider? GetRequestServices(HttpContextBase? httpContext)
    {
        if (TryGetRequestServices(httpContext?.Items, out var services))
        {
            return services;
        }

        var current = HttpContext.Current;
        if (current == null)
        {
            return null;
        }

        if (TryGetRequestServices(current.Items, out services))
        {
            return services;
        }

        try
        {
            return current.GetOwinContext().Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
        }
        catch (Exception)
        {
            // Fall back to no request services when OWIN is not initialized (for example at design time).
            return null;
        }
    }

    private static bool TryGetRequestServices(IDictionary? items, out IServiceProvider? services)
    {
        services = null;
        if (items?[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment &&
            environment.TryGetValue(AbpAspNetConsts.RequestServicesKey, out var value) &&
            value is IServiceProvider requestServices)
        {
            services = requestServices;
            return true;
        }

        return false;
    }
}
