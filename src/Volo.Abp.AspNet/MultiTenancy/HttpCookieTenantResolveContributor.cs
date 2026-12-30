using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Resolves the tenant identifier or name from a cookie (default cookie: <c>Abp.TenantId</c>).
/// </summary>
public class HttpCookieTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "HttpCookie";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var multiTenancyOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpMultiTenancyOptions>>().Value;
        var aspNetOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>().Value;

        if (!multiTenancyOptions.IsEnabled || !aspNetOptions.EnableCookieResolution)
        {
            return Task.CompletedTask;
        }

        var cookieValue = context.ServiceProvider
            .GetService<IOwinContextAccessor>()?
            .Context?
            .Request
            .Cookies[aspNetOptions.TenantIdResolveKey];

        if (!string.IsNullOrWhiteSpace(cookieValue))
        {
            context.TenantIdOrName = cookieValue!.Trim();
        }

        return Task.CompletedTask;
    }
}
