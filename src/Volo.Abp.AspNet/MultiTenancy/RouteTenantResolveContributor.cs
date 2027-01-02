using System.Threading.Tasks;
using System.Web;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Resolves the tenant identifier or name from the current ASP.NET MVC route values
/// (default key: <c>__tenant</c>).
/// </summary>
public class RouteTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "Route";

    private const string RouteDataEnvironmentKey = "System.Web.Routing.RouteData";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var multiTenancyOptions = context.ServiceProvider
            .GetRequiredService<IOptions<AbpMultiTenancyOptions>>()
            .Value;
        var aspNetOptions = context.ServiceProvider
            .GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>()
            .Value;

        if (!multiTenancyOptions.IsEnabled || !aspNetOptions.EnableRouteResolution)
        {
            return Task.CompletedTask;
        }

        var routeData = GetRouteData(context);
        if (
            routeData?.Values != null
            && routeData.Values.TryGetValue(aspNetOptions.TenantIdResolveKey, out var tenantValue)
            && tenantValue != null
        )
        {
            var value = tenantValue.ToString();
            if (!string.IsNullOrWhiteSpace(value))
            {
                context.TenantIdOrName = value!.Trim();
            }
        }

        return Task.CompletedTask;
    }

    protected virtual RouteData? GetRouteData(ITenantResolveContext context)
    {
        var owinContext = context.ServiceProvider.GetService<IOwinContextAccessor>()?.Context;
        if (
            owinContext != null
            && owinContext.Environment.TryGetValue(RouteDataEnvironmentKey, out var environmentValue)
            && environmentValue is RouteData environmentRouteData
        )
        {
            return environmentRouteData;
        }

        return HttpContext.Current?.Request?.RequestContext?.RouteData;
    }
}
