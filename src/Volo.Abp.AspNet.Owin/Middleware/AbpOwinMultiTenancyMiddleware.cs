using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Resolves the current tenant for an OWIN request and changes the ambient tenant
/// for the rest of the request pipeline.
/// </summary>
public class AbpOwinMultiTenancyMiddleware
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantConfigurationProvider _tenantConfigurationProvider;
    private readonly AbpMultiTenancyOptions _multiTenancyOptions;
    private readonly AbpAspNetOwinOptions _owinOptions;

    public AbpOwinMultiTenancyMiddleware(
        ICurrentTenant currentTenant,
        ITenantConfigurationProvider tenantConfigurationProvider,
        IOptions<AbpMultiTenancyOptions> multiTenancyOptions,
        IOptions<AbpAspNetOwinOptions> owinOptions)
    {
        _currentTenant = currentTenant;
        _tenantConfigurationProvider = tenantConfigurationProvider;
        _multiTenancyOptions = multiTenancyOptions.Value;
        _owinOptions = owinOptions.Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_owinOptions.EnableMultiTenancy || !_multiTenancyOptions.IsEnabled)
        {
            await next();
            return;
        }

        var tenant = await _tenantConfigurationProvider.GetAsync(saveResolveResult: true);

        using (_currentTenant.Change(tenant?.Id, tenant?.Name))
        {
            await next();
        }
    }
}
