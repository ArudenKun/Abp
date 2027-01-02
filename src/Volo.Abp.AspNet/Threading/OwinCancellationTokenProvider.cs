using System;
using System.Threading;
using System.Web;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Threading;

/// <summary>
/// Provides the cancellation token associated with the current OWIN request.
/// Falls back to the System.Web client-disconnected token when hosted directly.
/// </summary>
public class OwinCancellationTokenProvider : CancellationTokenProviderBase
{
    private readonly IOwinContextAccessor _owinContextAccessor;

    public OwinCancellationTokenProvider(
        IAmbientScopeProvider<CancellationTokenOverride> cancellationTokenOverrideScopeProvider,
        IOwinContextAccessor owinContextAccessor)
        : base(cancellationTokenOverrideScopeProvider)
    {
        _owinContextAccessor = owinContextAccessor;
    }

    public override CancellationToken Token
    {
        get
        {
            if (OverrideValue != null)
            {
                return OverrideValue.CancellationToken;
            }

            var owinContext = _owinContextAccessor.Context;
            if (owinContext != null)
            {
                return owinContext.Request.CallCancelled;
            }

            try
            {
                var httpContext = HttpContext.Current;
                if (httpContext?.Response != null)
                {
                    return httpContext.Response.ClientDisconnectedToken;
                }
            }
            catch (PlatformNotSupportedException)
            {
            }
            catch (NotSupportedException)
            {
            }
            catch (InvalidOperationException)
            {
            }

            return CancellationToken.None;
        }
    }
}
