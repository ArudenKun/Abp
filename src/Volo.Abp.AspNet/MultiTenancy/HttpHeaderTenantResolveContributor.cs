using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Resolves the tenant identifier or name from an HTTP header (default header: <c>Abp.TenantId</c>).
/// </summary>
public class HttpHeaderTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "HttpHeader";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var multiTenancyOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpMultiTenancyOptions>>().Value;
        var aspNetOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>().Value;

        if (!multiTenancyOptions.IsEnabled || !aspNetOptions.EnableHeaderResolution)
        {
            return Task.CompletedTask;
        }

        var headerValue = context.ServiceProvider
            .GetService<IOwinContextAccessor>()?
            .Context?
            .Request
            .Headers[aspNetOptions.TenantIdResolveKey];

        if (!string.IsNullOrWhiteSpace(headerValue))
        {
            context.TenantIdOrName = headerValue!.Trim();
        }

        return Task.CompletedTask;
    }
}
