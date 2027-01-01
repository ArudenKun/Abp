using Microsoft.Extensions.DependencyInjection;
using Owin;
using Volo.Abp.AspNet.Owin.Middleware;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// OWIN application builder extensions for ABP dynamic claims.
/// </summary>
public static class AbpDynamicClaimsOwinAppBuilderExtensions
{
    /// <summary>
    /// Registers the OWIN dynamic claims middleware. Must run after <c>app.UseAbp()</c> so
    /// that the per-request service scope is available.
    /// </summary>
    public static IAppBuilder UseAbpDynamicClaims(this IAppBuilder app)
    {
        Check.NotNull(app, nameof(app));

        app.Use(
            (context, next) =>
                context
                    .GetAbpRequestServices()
                    .GetRequiredService<AbpOwinDynamicClaimsMiddleware>()
                    .InvokeAsync(context, next)
        );

        return app;
    }

    /// <summary>
    /// Alias matching modern ABP's <c>UseDynamicClaims()</c> extension name.
    /// </summary>
    public static IAppBuilder UseDynamicClaims(this IAppBuilder app)
    {
        return app.UseAbpDynamicClaims();
    }
}
