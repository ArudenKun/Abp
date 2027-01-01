using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc.Localization;

/// <summary>
/// Culture-aware URL generation helpers for route-based localization.
/// </summary>
public static class AbpCultureUrlHelper
{
    public static bool IsRouteBasedCultureEnabled(IServiceProvider? services)
    {
        if (services == null)
        {
            return false;
        }

        var aspNetOptions = services.GetService(
            typeof(IOptions<AbpAspNetLocalizationOptions>)
        ) as IOptions<AbpAspNetLocalizationOptions>;
        if (aspNetOptions?.Value.UseRouteBasedCulture == true)
        {
            return true;
        }

        var requestOptions = services.GetService(
            typeof(IOptions<AbpRequestLocalizationOptions>)
        ) as IOptions<AbpRequestLocalizationOptions>;
        return requestOptions?.Value.UseRouteBasedCulture == true;
    }

    public static bool TryGetRouteCulture(
        HttpContextBase? httpContext,
        RouteData? routeData,
        IServiceProvider? services,
        out string culture)
    {
        culture = string.Empty;
        if (!IsRouteBasedCultureEnabled(services))
        {
            return false;
        }

        var routeCulture = routeData?.Values != null &&
                           routeData.Values.TryGetValue("culture", out var value) &&
                           value != null
            ? Convert.ToString(value, CultureInfo.InvariantCulture)
            : null;

        if (string.IsNullOrWhiteSpace(routeCulture) &&
            httpContext?.Request?.Path != null)
        {
            routeCulture = TryGetCultureFromPath(
                httpContext.Request.Path,
                services
            );
        }

        if (string.IsNullOrWhiteSpace(routeCulture))
        {
            return false;
        }

        culture = routeCulture!.Trim();
        return true;
    }

    public static string? TryGetCultureFromPath(string? path, IServiceProvider? services)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var languages = (services?.GetService(typeof(IOptions<AbpLocalizationOptions>))
                            as IOptions<AbpLocalizationOptions>)?.Value.Languages;
        var trimmed = path!.TrimStart('/');
        var slashIndex = trimmed.IndexOf('/');
        var segment = slashIndex >= 0
            ? trimmed.Substring(0, slashIndex)
            : trimmed;
        if (string.IsNullOrWhiteSpace(segment))
        {
            return null;
        }

        if (languages == null || languages.Count == 0)
        {
            return null;
        }

        return languages.Any(language =>
            string.Equals(language.CultureName, segment, StringComparison.OrdinalIgnoreCase)
        )
            ? segment
            : null;
    }

    public static UrlHelper Wrap(
        UrlHelper urlHelper,
        RequestContext? requestContext,
        HttpContextBase? httpContext)
    {
        if (urlHelper is AbpCultureAwareUrlHelper)
        {
            return urlHelper;
        }

        var services = AbpMvcRequestServicesHelper.GetRequestServices(httpContext);
        if (!TryGetRouteCulture(
                httpContext,
                requestContext?.RouteData,
                services,
                out var culture))
        {
            return urlHelper;
        }

        return new AbpCultureAwareUrlHelper(urlHelper, culture);
    }

    public static string PrefixUrl(string? url, string? culture)
    {
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(culture))
        {
            return url ?? string.Empty;
        }

        var value = url!.Trim();
        if (value == "#" ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        var encodedCulture = Uri.EscapeDataString(culture!.Trim());
        if (value.StartsWith("~/", StringComparison.Ordinal))
        {
            var remainder = value.Substring(2);
            if (IsCulturePrefix(remainder, culture))
            {
                return value;
            }

            return string.IsNullOrEmpty(remainder)
                ? "~/" + encodedCulture
                : "~/" + encodedCulture + "/" + remainder;
        }

        if (value.StartsWith("/", StringComparison.Ordinal))
        {
            var path = value;
            var suffixIndex = path.IndexOfAny(new[] { '?', '#' });
            var suffix = suffixIndex >= 0 ? path.Substring(suffixIndex) : string.Empty;
            if (suffixIndex >= 0)
            {
                path = path.Substring(0, suffixIndex);
            }

            if (path == "/")
            {
                return "/" + encodedCulture + suffix;
            }

            if (IsCulturePrefix(path.TrimStart('/'), culture))
            {
                return value;
            }

            return "/" + encodedCulture + path + suffix;
        }

        return value;
    }

    private static bool IsCulturePrefix(string path, string culture)
    {
        var slashIndex = path.IndexOf('/');
        var firstSegment = slashIndex >= 0
            ? path.Substring(0, slashIndex)
            : path;
        return string.Equals(firstSegment, culture, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// A <see cref="UrlHelper"/> wrapper that injects the current route culture into generated URLs.
/// </summary>
public class AbpCultureAwareUrlHelper : UrlHelper
{
    protected UrlHelper Inner { get; }
    protected string Culture { get; }

    public AbpCultureAwareUrlHelper(UrlHelper inner, string culture)
        : base(inner.RequestContext, inner.RouteCollection)
    {
        Inner = Check.NotNull(inner, nameof(inner));
        Culture = Check.NotNullOrWhiteSpace(culture, nameof(culture));
    }

    public override string Action()
    {
        return AbpCultureUrlHelper.PrefixUrl(Inner.Action(), Culture);
    }

    public override string Action(string actionName)
    {
        return Inner.Action(actionName, AddCulture((RouteValueDictionary?)null));
    }

    public override string Action(string actionName, object routeValues)
    {
        return Inner.Action(actionName, AddCulture(routeValues));
    }

    public override string Action(string actionName, RouteValueDictionary routeValues)
    {
        return Inner.Action(actionName, AddCulture(routeValues));
    }

    public override string Action(string actionName, string controllerName)
    {
        return Inner.Action(
            actionName,
            controllerName,
            AddCulture((RouteValueDictionary?)null)
        );
    }

    public override string Action(string actionName, string controllerName, object routeValues)
    {
        return Inner.Action(actionName, controllerName, AddCulture(routeValues));
    }

    public override string Action(string actionName, string controllerName, RouteValueDictionary routeValues)
    {
        return Inner.Action(actionName, controllerName, AddCulture(routeValues));
    }

    public override string Action(
        string actionName,
        string controllerName,
        RouteValueDictionary routeValues,
        string protocol)
    {
        return Inner.Action(actionName, controllerName, AddCulture(routeValues), protocol);
    }

    public override string Action(
        string actionName,
        string controllerName,
        object routeValues,
        string protocol)
    {
        return Inner.Action(actionName, controllerName, AddCulture(routeValues), protocol);
    }

    public override string Action(
        string actionName,
        string controllerName,
        RouteValueDictionary routeValues,
        string protocol,
        string hostName)
    {
        return Inner.Action(
            actionName,
            controllerName,
            AddCulture(routeValues),
            protocol,
            hostName
        );
    }

    public override string RouteUrl(object routeValues)
    {
        return Inner.RouteUrl(AddCulture(routeValues));
    }

    public override string RouteUrl(RouteValueDictionary routeValues)
    {
        return Inner.RouteUrl(AddCulture(routeValues));
    }

    public override string RouteUrl(string routeName)
    {
        return Inner.RouteUrl(routeName, AddCulture((RouteValueDictionary?)null));
    }

    public override string RouteUrl(string routeName, object routeValues)
    {
        return Inner.RouteUrl(routeName, AddCulture(routeValues));
    }

    public override string RouteUrl(string routeName, RouteValueDictionary routeValues)
    {
        return Inner.RouteUrl(routeName, AddCulture(routeValues));
    }

    public override string RouteUrl(string routeName, object routeValues, string protocol)
    {
        return Inner.RouteUrl(routeName, AddCulture(routeValues), protocol);
    }

    public override string RouteUrl(
        string routeName,
        RouteValueDictionary routeValues,
        string protocol,
        string hostName)
    {
        return Inner.RouteUrl(routeName, AddCulture(routeValues), protocol, hostName);
    }

    public override string HttpRouteUrl(string routeName, object routeValues)
    {
        return Inner.HttpRouteUrl(routeName, AddCulture(routeValues));
    }

    public override string HttpRouteUrl(string routeName, RouteValueDictionary routeValues)
    {
        return Inner.HttpRouteUrl(routeName, AddCulture(routeValues));
    }

    public override string Content(string contentPath)
    {
        return Inner.Content(contentPath);
    }

    public override string Encode(string url)
    {
        return Inner.Encode(url);
    }

    public override bool IsLocalUrl(string url)
    {
        return Inner.IsLocalUrl(url);
    }

    protected virtual RouteValueDictionary AddCulture(object? routeValues)
    {
        return AddCulture(routeValues == null ? null : new RouteValueDictionary(routeValues));
    }

    protected virtual RouteValueDictionary AddCulture(RouteValueDictionary? routeValues)
    {
        var values = routeValues == null
            ? new RouteValueDictionary()
            : new RouteValueDictionary(routeValues);

        if (!HasCultureValue(values))
        {
            values["culture"] = Culture;
        }

        return values;
    }

    private static bool HasCultureValue(RouteValueDictionary values)
    {
        foreach (var key in values.Keys)
        {
            if (string.Equals(key, "culture", StringComparison.OrdinalIgnoreCase) &&
                values[key] != null &&
                !string.IsNullOrWhiteSpace(values[key]?.ToString()))
            {
                return true;
            }
        }

        return false;
    }
}
