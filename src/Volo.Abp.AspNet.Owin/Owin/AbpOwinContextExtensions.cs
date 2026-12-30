using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// OWIN context helpers for ABP request services.
/// </summary>
public static class AbpOwinContextExtensions
{
    /// <summary>
    /// Gets the per-request service provider stored by the ABP OWIN request scope middleware.
    /// </summary>
    public static IServiceProvider GetAbpRequestServices(this IOwinContext context)
    {
        Check.NotNull(context, nameof(context));

        var services = context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
        if (services == null)
        {
            throw new AbpException(
                "The request service scope has not been initialized. " +
                "Make sure the ABP OWIN request scope middleware (app.UseAbp()) runs before accessing request services."
            );
        }

        return services;
    }
}
