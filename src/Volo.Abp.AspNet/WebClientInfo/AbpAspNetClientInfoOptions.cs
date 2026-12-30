namespace Volo.Abp.AspNet.WebClientInfo;

/// <summary>
/// Options for <see cref="OwinWebClientInfoProvider"/>.
/// </summary>
public class AbpAspNetClientInfoOptions
{
    /// <summary>
    /// When true, the first address in the <c>X-Forwarded-For</c> header is used as the client IP address
    /// when present (legacy ABP behavior, suitable behind a trusted reverse proxy).
    /// When false, the OWIN connection remote IP address is preferred (modern behavior).
    /// Default: false.
    /// </summary>
    public bool UseXForwardedForHeader { get; set; }

    /// <summary>
    /// When true, falls back to <see cref="System.Web.HttpContext.Current"/> when the OWIN connection
    /// does not expose a remote IP address. Default: true.
    /// </summary>
    public bool EnableSystemWebFallback { get; set; } = true;
}
