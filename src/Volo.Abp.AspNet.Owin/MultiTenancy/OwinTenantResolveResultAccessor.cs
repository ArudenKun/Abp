using Microsoft.Owin;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Stores the resolved tenant result in the current OWIN request environment,
/// allowing the result saved by <c>ITenantConfigurationProvider.GetAsync(saveResolveResult: true)</c>
/// to be read later during the same request.
/// </summary>
public class OwinTenantResolveResultAccessor : ITenantResolveResultAccessor
{
    public const string EnvironmentKey = "Abp.TenantResolveResult";

    private readonly IOwinContextAccessor _owinContextAccessor;

    public OwinTenantResolveResultAccessor(IOwinContextAccessor owinContextAccessor)
    {
        _owinContextAccessor = owinContextAccessor;
    }

    public TenantResolveResult? Result
    {
        get
        {
            var context = _owinContextAccessor.Context;
            return context?.Get<TenantResolveResult>(EnvironmentKey);
        }
        set
        {
            var context = _owinContextAccessor.Context;
            if (context == null)
            {
                return;
            }

            if (value == null)
            {
                context.Environment.Remove(EnvironmentKey);
            }
            else
            {
                context.Set(EnvironmentKey, value);
            }
        }
    }
}
