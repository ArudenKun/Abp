using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Web;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// Reads the current principal from the OWIN request, falling back to <see cref="HttpContext.Current"/>
/// and <see cref="Thread.CurrentPrincipal"/>. Legacy principals are converted to claims principals.
/// </summary>
public class OwinCurrentPrincipalAccessor : CurrentPrincipalAccessorBase, ISingletonDependency
{
    private readonly IOwinContextAccessor _owinContextAccessor;

    public OwinCurrentPrincipalAccessor(IOwinContextAccessor owinContextAccessor)
    {
        _owinContextAccessor = owinContextAccessor;
    }

    protected override ClaimsPrincipal GetClaimsPrincipal()
    {
        var owinPrincipal = _owinContextAccessor.Context?.Request.User;
        var httpContextPrincipal = HttpContext.Current?.User;
        var threadPrincipal = Thread.CurrentPrincipal;

        // Prefer the first authenticated principal. This avoids losing authentication when
        // OWIN and System.Web keep different (but related) principal instances.
        IPrincipal? fallback = null;
        foreach (var candidate in new IPrincipal?[] { owinPrincipal, httpContextPrincipal, threadPrincipal })
        {
            if (candidate == null)
            {
                continue;
            }

            fallback ??= candidate;

            var converted = AbpClaimsPrincipalConverter.ToClaimsPrincipal(candidate);
            if (converted.Identity?.IsAuthenticated == true)
            {
                return converted;
            }
        }

        return fallback != null
            ? AbpClaimsPrincipalConverter.ToClaimsPrincipal(fallback)
            : new ClaimsPrincipal(new ClaimsIdentity());
    }
}
