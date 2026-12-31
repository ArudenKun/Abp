using System.Collections.Generic;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// Options for security headers, HTTPS redirection and HSTS in the OWIN pipeline.
/// </summary>
public class AbpAspNetSecurityOptions
{
    public bool EnableSecurityHeaders { get; set; } = true;

    public bool EnableHttpsRedirection { get; set; } = false;

    public bool EnableHsts { get; set; } = false;

    /// <summary>
    /// HSTS max-age in seconds. Default: 1 year.
    /// </summary>
    public int HstsMaxAgeSeconds { get; set; } = 31536000;

    public bool HstsIncludeSubDomains { get; set; } = true;

    public bool HstsPreload { get; set; } = false;

    public int? HttpsPort { get; set; }

    public string XContentTypeOptions { get; set; } = "nosniff";

    public string XFrameOptions { get; set; } = "SAMEORIGIN";

    public string ReferrerPolicy { get; set; } = "strict-origin-when-cross-origin";

    public string PermissionsPolicy { get; set; } = "camera=(), microphone=(), geolocation=()";

    public bool EnableContentSecurityPolicy { get; set; } = true;

    /// <summary>
    /// Content-Security-Policy value. The default only restricts framing so inline scripts in existing layouts stay compatible.
    /// </summary>
    public string ContentSecurityPolicy { get; set; } = "frame-ancestors 'self'";

    public bool TrustForwardedProtoHeader { get; set; } = false;

    public List<string> IgnoredPaths { get; } = new List<string> { "/health" };
}
