using System.Web.Mvc;
using System.Web.Routing;

namespace Volo.Abp.AspNet.Mvc.Extensions;

/// <summary>
/// MVC route helpers for ABP applications.
/// </summary>
public static class AbpMvcRouteExtensions
{
    private const string StaticFileRegex =
        @"(?i).*\.(?:css|js|mjs|map|json|png|jpe?g|gif|webp|svg|ico|woff2?|ttf|eot|otf|txt|xml|html?|wasm)$";

    /// <summary>
    /// Ignores browser/tooling requests for static files, source maps and DevTools well-known
    /// paths so missing files are not routed to MVC controllers (or turned into HTML error pages).
    /// </summary>
    public static void IgnoreAbpStaticFiles(this RouteCollection routes)
    {
        Check.NotNull(routes, nameof(routes));

        routes.IgnoreRoute(".well-known/{*pathInfo}");
        routes.IgnoreRoute("devtools/{*pathInfo}");
        routes.IgnoreRoute(
            "{*allStaticFiles}",
            new { allStaticFiles = StaticFileRegex }
        );
    }
}
