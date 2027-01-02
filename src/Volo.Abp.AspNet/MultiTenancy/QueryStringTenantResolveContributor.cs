using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Resolves the tenant identifier or name from the request query string
/// (default key: <c>__tenant</c>).
/// </summary>
public class QueryStringTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "QueryString";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var multiTenancyOptions = context.ServiceProvider
            .GetRequiredService<IOptions<AbpMultiTenancyOptions>>()
            .Value;
        var aspNetOptions = context.ServiceProvider
            .GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>()
            .Value;

        if (!multiTenancyOptions.IsEnabled || !aspNetOptions.EnableQueryStringResolution)
        {
            return Task.CompletedTask;
        }

        var request = context.ServiceProvider.GetService<IOwinContextAccessor>()?.Context?.Request;
        if (request == null)
        {
            return Task.CompletedTask;
        }

        var tenantValue = request.Query[aspNetOptions.TenantIdResolveKey];
        if (!string.IsNullOrWhiteSpace(tenantValue))
        {
            context.TenantIdOrName = tenantValue!.Trim();
        }

        return Task.CompletedTask;
    }
}
