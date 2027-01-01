using System;
using System.Collections.Generic;

namespace Volo.Abp.AspNet.Security.AntiForgery;

/// <summary>
/// Options for automatic ASP.NET anti-forgery validation.
/// Defaults mirror modern and legacy ABP behavior: enabled, automatic validation for unsafe
/// methods, ignored safe methods, and cookie-aware validation for browser requests.
/// </summary>
public class AbpAntiForgeryOptions
{
    /// <summary>
    /// Enables anti-forgery validation globally.
    /// Default: true.
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Enables automatic validation for non-ignored HTTP methods.
    /// Set to false to validate only actions marked with
    /// <see cref="ValidateAbpAntiForgeryTokenAttribute"/>.
    /// Default: true.
    /// </summary>
    public bool AutoValidate { get; set; } = true;

    /// <summary>
    /// HTTP methods that are ignored by automatic validation.
    /// Default: GET, HEAD, OPTIONS, TRACE.
    /// </summary>
    public HashSet<string> IgnoredHttpMethods { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "GET",
        "HEAD",
        "OPTIONS",
        "TRACE"
    };

    /// <summary>
    /// Name of the authentication cookie used to decide whether a browser request must be validated.
    /// Default: ".AspNet.ApplicationCookie".
    /// </summary>
    public string AuthorizationCookieName { get; set; } = ".AspNet.ApplicationCookie";

    /// <summary>
    /// Name of the standard ASP.NET MVC anti-forgery cookie.
    /// Default: "__RequestVerificationToken".
    /// </summary>
    public string ValidationCookieName { get; set; } = "__RequestVerificationToken";

    /// <summary>
    /// Header name carrying the anti-forgery token for AJAX / Web API requests.
    /// Default: "RequestVerificationToken".
    /// </summary>
    public string TokenHeaderName { get; set; } = "RequestVerificationToken";

    /// <summary>
    /// Form field name carrying the anti-forgery token for MVC form posts.
    /// Default: "__RequestVerificationToken".
    /// </summary>
    public string TokenFormFieldName { get; set; } = "__RequestVerificationToken";

    /// <summary>
    /// Options for the JavaScript-readable anti-forgery token cookie (XSRF-TOKEN by default).
    /// </summary>
    public AbpAntiForgeryTokenCookieOptions TokenCookie { get; } =
        new AbpAntiForgeryTokenCookieOptions();

    /// <summary>
    /// Predicate to filter controller types for automatic validation.
    /// Return true to validate the type. Default: returns true for all controller types.
    /// </summary>
    public Predicate<Type> AutoValidateFilter { get; set; } = _ => true;

    /// <summary>
    /// Modern ABP alias for <see cref="IgnoredHttpMethods"/>.
    /// </summary>
    public HashSet<string> AutoValidateIgnoredHttpMethods => IgnoredHttpMethods;
}

/// <summary>
/// Options for the JavaScript-readable anti-forgery token cookie.
/// </summary>
public class AbpAntiForgeryTokenCookieOptions
{
    /// <summary>
    /// Cookie name. Default: "XSRF-TOKEN".
    /// </summary>
    public string Name { get; set; } = "XSRF-TOKEN";

    /// <summary>
    /// Cookie lifetime. Default: 10 years.
    /// </summary>
    public TimeSpan Expiration { get; set; } = TimeSpan.FromDays(3650);

    /// <summary>
    /// Cookie path. Default: "/".
    /// </summary>
    public string Path { get; set; } = "/";

    /// <summary>
    /// Optional cookie domain.
    /// </summary>
    public string? Domain { get; set; }

    /// <summary>
    /// Mark the cookie secure even when the current request is not HTTPS.
    /// </summary>
    public bool Secure { get; set; }

    /// <summary>
    /// Whether the cookie should be hidden from JavaScript. Default: false.
    /// The XSRF token cookie must stay readable by the browser client.
    /// </summary>
    public bool HttpOnly { get; set; }
}
