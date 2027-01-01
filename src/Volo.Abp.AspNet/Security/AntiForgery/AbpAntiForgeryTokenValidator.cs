using System;
using System.IO;
using System.Linq;
using System.Web;

namespace Volo.Abp.AspNet.Security.AntiForgery;

/// <summary>
/// Shared helpers for validating ASP.NET MVC anti-forgery tokens across MVC and Web API.
/// </summary>
public static class AbpAntiForgeryTokenValidator
{
    /// <summary>
    /// Returns true when the request carries an authentication cookie or an anti-forgery cookie.
    /// Non-browser clients with neither cookie are skipped, matching ABP behavior.
    /// </summary>
    public static bool ShouldValidateForCookies(
        AbpAntiForgeryOptions options,
        bool hasAuthorizationCookie,
        bool hasValidationCookie)
    {
        if (hasAuthorizationCookie)
        {
            return true;
        }

        return hasValidationCookie;
    }

    /// <summary>
    /// Returns true when the HTTP method is ignored by automatic validation.
    /// </summary>
    public static bool IsIgnoredHttpMethod(AbpAntiForgeryOptions options, string? httpMethod)
    {
        if (string.IsNullOrWhiteSpace(httpMethod))
        {
            return false;
        }

        return options.IgnoredHttpMethods.Contains(httpMethod!);
    }

    /// <summary>
    /// Validates the anti-forgery cookie token and request token pair using ASP.NET MVC's
    /// standard <see cref="AntiForgery.Validate(string, string)"/> implementation.
    /// </summary>
    public static bool IsValid(string? validationCookieToken, string? requestToken)
    {
        if (string.IsNullOrWhiteSpace(validationCookieToken) || string.IsNullOrWhiteSpace(requestToken))
        {
            return false;
        }

        var previousContext = HttpContext.Current;
        try
        {
            if (previousContext == null)
            {
                var request = new HttpRequest("", "http://localhost/", "");
                var response = new HttpResponse(new StringWriter());
                HttpContext.Current = new HttpContext(request, response);
            }

            global::System.Web.Helpers.AntiForgery.Validate(validationCookieToken, requestToken);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (previousContext == null)
            {
                HttpContext.Current = null;
            }
        }
    }

    public static string? GetHeaderToken(string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return null;
        }

        return headerValue!
            .Split(',')
            .Select(part => part.Trim())
            .LastOrDefault(part => !string.IsNullOrEmpty(part));
    }
}
