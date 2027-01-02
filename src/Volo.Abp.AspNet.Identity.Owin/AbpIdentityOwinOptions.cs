using System;
using Microsoft.Owin;
using Microsoft.Owin.Security.Cookies;

namespace Volo.Abp.Identity.Owin;

public class AbpIdentityOwinOptions
{
    public string LoginPath { get; set; } = "/Account/Login";

    public string CookieName { get; set; } = ".AspNet.ApplicationCookie";

    public TimeSpan ExpireTimeSpan { get; set; } = TimeSpan.FromDays(14);

    public bool SlidingExpiration { get; set; } = true;

    public bool CookieHttpOnly { get; set; } = true;

    public CookieSecureOption CookieSecure { get; set; } = CookieSecureOption.SameAsRequest;

    public SameSiteMode CookieSameSite { get; set; } = SameSiteMode.Lax;

    /// <summary>
    /// Enables periodic security stamp validation for authentication cookies.
    /// Default: true.
    /// </summary>
    public bool ValidateSecurityStamp { get; set; } = true;

    /// <summary>
    /// Security stamp validation interval. Default: 30 minutes.
    /// </summary>
    public TimeSpan SecurityStampValidationInterval { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Validates that the session referenced by the authentication cookie still exists.
    /// Default: true.
    /// </summary>
    public bool ValidateSession { get; set; } = true;
}
