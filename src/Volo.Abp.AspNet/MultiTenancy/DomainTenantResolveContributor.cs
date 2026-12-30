using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Resolves the tenant name from the request host name using the configured
/// <see cref="AbpAspNetMultiTenancyOptions.DomainFormat"/> (for example <c>{0}.example.com</c>).
/// </summary>
public class DomainTenantResolveContributor : TenantResolveContributorBase
{
    public const string ContributorName = "Domain";

    public override string Name => ContributorName;

    public override Task ResolveAsync(ITenantResolveContext context)
    {
        var multiTenancyOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpMultiTenancyOptions>>().Value;
        var aspNetOptions = context.ServiceProvider.GetRequiredService<IOptions<AbpAspNetMultiTenancyOptions>>().Value;

        if (!multiTenancyOptions.IsEnabled ||
            !aspNetOptions.EnableDomainResolution ||
            string.IsNullOrWhiteSpace(aspNetOptions.DomainFormat))
        {
            return Task.CompletedTask;
        }

        var request = context.ServiceProvider.GetService<IOwinContextAccessor>()?.Context?.Request;
        var hostName = GetHostName(request);
        if (string.IsNullOrWhiteSpace(hostName))
        {
            return Task.CompletedTask;
        }

        var tenantName = DomainTenantFormatMatcher.TryExtractTenantName(aspNetOptions.DomainFormat, hostName);
        if (!string.IsNullOrWhiteSpace(tenantName))
        {
            context.TenantIdOrName = tenantName;
        }

        return Task.CompletedTask;
    }

    protected virtual string? GetHostName(Microsoft.Owin.IOwinRequest? request)
    {
        if (request == null)
        {
            return null;
        }

        try
        {
            if (request.Uri != null && !string.IsNullOrWhiteSpace(request.Uri.Host))
            {
                return request.Uri.Host;
            }
        }
        catch (Exception)
        {
            // Uri requires a host header; fall back to the raw host header below.
        }

        var host = request.Host.Value;
        if (string.IsNullOrWhiteSpace(host))
        {
            host = request.Headers["Host"];
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            return null;
        }

        host = host!.Trim();
        if (host.StartsWith("[", StringComparison.Ordinal))
        {
            var closingIndex = host.IndexOf(']');
            return closingIndex > 0 ? host.Substring(1, closingIndex - 1) : host;
        }

        var colonIndex = host.IndexOf(':');
        return colonIndex > 0 ? host.Substring(0, colonIndex) : host;
    }
}
