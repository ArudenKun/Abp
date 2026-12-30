using System;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Resolves scoped services from the per-request OWIN service scope.
/// The OWIN middleware stores the request's <see cref="IServiceProvider"/> in
/// <see cref="AbpAspNetConsts.RequestServicesKey"/> of the OWIN environment.
/// </summary>
public class OwinClientScopeServiceProviderAccessor : IClientScopeServiceProviderAccessor, ISingletonDependency
{
    private readonly IOwinContextAccessor _owinContextAccessor;

    public OwinClientScopeServiceProviderAccessor(IOwinContextAccessor owinContextAccessor)
    {
        _owinContextAccessor = owinContextAccessor;
    }

    public virtual IServiceProvider ServiceProvider
    {
        get
        {
            var owinContext = _owinContextAccessor.Context;
            if (owinContext == null)
            {
                throw new AbpException(
                    $"{nameof(OwinClientScopeServiceProviderAccessor)} can only be used inside an OWIN request!"
                );
            }

            var services = owinContext.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
            if (services == null)
            {
                throw new AbpException(
                    $"The request service scope has not been initialized. " +
                    $"Make sure the ABP OWIN request scope middleware is registered before using {nameof(OwinClientScopeServiceProviderAccessor)}!"
                );
            }

            return services;
        }
    }
}
