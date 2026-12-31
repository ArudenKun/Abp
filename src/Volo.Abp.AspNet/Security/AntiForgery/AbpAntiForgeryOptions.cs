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
    /// Predicate to filter controller types for automatic validation.
    /// Return true to validate the type. Default: returns true for all controller types.
    /// </summary>
    public Predicate<Type> AutoValidateFilter { get; set; } = _ => true;
}
