using System;
using System.Collections.Generic;
using System.Web;
using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.Extensions;

internal static class AbpMvcRequestServicesHelper
{
    public static IServiceProvider? GetRequestServices(HttpContextBase? httpContext)
    {
        if (httpContext != null &&
            httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment &&
            environment.TryGetValue(AbpAspNetConsts.RequestServicesKey, out var value) &&
            value is IServiceProvider services)
        {
            return services;
        }

        var current = HttpContext.Current;
        if (current == null)
        {
            return null;
        }

        return current.GetOwinContext().Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
    }
}
