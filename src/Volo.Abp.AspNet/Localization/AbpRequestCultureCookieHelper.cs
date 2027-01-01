using System;
using System.Globalization;
using System.Web;
using Microsoft.Owin;
using Volo.Abp.AspNet;

namespace Volo.Abp.AspNet.Localization;

/// <summary>
/// Helpers for reading and writing the request culture cookies used by route-based localization.
/// </summary>
public static class AbpRequestCultureCookieHelper
{
    /// <summary>
    /// Standard ASP.NET Core compatible request culture cookie name.
    /// </summary>
    public const string AspNetCoreCultureCookieName = ".AspNetCore.Culture";

    public static string BuildCookieValue(CultureInfo culture, CultureInfo uiCulture)
    {
        return string.Equals(culture.Name, uiCulture.Name, StringComparison.OrdinalIgnoreCase)
            ? culture.Name
            : culture.Name + ";" + uiCulture.Name;
    }

    public static string BuildAspNetCoreCookieValue(CultureInfo culture, CultureInfo uiCulture)
    {
        return "c=" + culture.Name + "|uic=" + uiCulture.Name;
    }

    public static void SetCultureCookie(
        IOwinContext context,
        string cookieName,
        CultureInfo culture,
        CultureInfo uiCulture)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNullOrWhiteSpace(cookieName, nameof(cookieName));
        Check.NotNull(culture, nameof(culture));
        Check.NotNull(uiCulture, nameof(uiCulture));

        var options = new CookieOptions
        {
            Path = "/",
            HttpOnly = false,
            Secure = context.Request.IsSecure,
            Expires = DateTime.UtcNow.AddYears(2)
        };

        context.Response.Cookies.Append(
            cookieName,
            BuildCookieValue(culture, uiCulture),
            options
        );
        context.Response.Cookies.Append(
            AspNetCoreCultureCookieName,
            BuildAspNetCoreCookieValue(culture, uiCulture),
            options
        );
    }

    public static void SetCultureCookie(
        HttpContextBase httpContext,
        string cookieName,
        CultureInfo culture,
        CultureInfo uiCulture)
    {
        Check.NotNull(httpContext, nameof(httpContext));
        Check.NotNullOrWhiteSpace(cookieName, nameof(cookieName));
        Check.NotNull(culture, nameof(culture));
        Check.NotNull(uiCulture, nameof(uiCulture));

        var expires = DateTime.UtcNow.AddYears(2);
        var secure = httpContext.Request.IsSecureConnection;

        httpContext.Response.Cookies.Set(
            new HttpCookie(cookieName, BuildCookieValue(culture, uiCulture))
            {
                Path = "/",
                HttpOnly = false,
                Secure = secure,
                Expires = expires
            }
        );

        httpContext.Response.Cookies.Set(
            new HttpCookie(
                AspNetCoreCultureCookieName,
                BuildAspNetCoreCookieValue(culture, uiCulture)
            )
            {
                Path = "/",
                HttpOnly = false,
                Secure = secure,
                Expires = expires
            }
        );
    }

    public static bool TryParseAspNetCoreCookie(
        string? value,
        out string? cultureName,
        out string? uiCultureName)
    {
        cultureName = null;
        uiCultureName = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var decodedValue = Uri.UnescapeDataString(value!.Trim());
        foreach (var part in decodedValue.Split('|'))
        {
            var separatorIndex = part.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = part.Substring(0, separatorIndex).Trim();
            var name = Uri.UnescapeDataString(part.Substring(separatorIndex + 1).Trim());
            if (string.Equals(key, "c", StringComparison.OrdinalIgnoreCase))
            {
                cultureName = name;
            }
            else if (string.Equals(key, "uic", StringComparison.OrdinalIgnoreCase))
            {
                uiCultureName = name;
            }
        }

        return !string.IsNullOrWhiteSpace(cultureName) ||
               !string.IsNullOrWhiteSpace(uiCultureName);
    }
}
