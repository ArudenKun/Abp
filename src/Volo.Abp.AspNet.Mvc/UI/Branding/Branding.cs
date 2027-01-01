using System;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;

namespace Volo.Abp.Ui.Branding;

public static class AbpBrandingHtmlHelperExtensions
{
    public static IBrandingProvider GetBranding(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        return services?.GetService<IBrandingProvider>() ?? new DefaultBrandingProvider();
    }

    public static string ResolveBrandingUrl(this UrlHelper urlHelper, string? url)
    {
        Check.NotNull(urlHelper, nameof(urlHelper));

        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        var value = url!.Trim();
        if (IsExternalOrSpecialUrl(value))
        {
            return value;
        }

        var contentPath = value.StartsWith("~/", StringComparison.Ordinal)
            ? value
            : "~/" + value.TrimStart('~', '/');
        return urlHelper.Content(contentPath);
    }

    public static string ResolveBrandingCssUrl(this UrlHelper urlHelper, string? url)
    {
        var resolved = urlHelper.ResolveBrandingUrl(url);
        return resolved.Replace("'", "\\'");
    }

    private static bool IsExternalOrSpecialUrl(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("//", StringComparison.Ordinal) ||
               url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
               url.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
               url == "#";
    }
}
