using System;
using System.Linq;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.Threading;
using Volo.Abp.UI.Navigation;

namespace Volo.Abp.AspNet.Mvc.UI.Navigation;

/// <summary>
/// HtmlHelper extensions that resolve ABP navigation menus from the current request scope.
/// </summary>
public static class AbpNavigationHtmlHelperExtensions
{
    public static ApplicationMenu GetMenu(this HtmlHelper htmlHelper, string menuName)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(menuName, nameof(menuName));

        var services = AbpMvcRequestServicesHelper.GetRequestServices(htmlHelper.ViewContext?.HttpContext);
        if (services == null)
        {
            return new ApplicationMenu(menuName);
        }

        var menuManager = services.GetRequiredService<IMenuManager>();
        return AsyncHelper.RunSync(() => menuManager.GetAsync(menuName));
    }

    public static ApplicationMenu GetMainMenu(this HtmlHelper htmlHelper)
    {
        return htmlHelper.GetMenu(StandardMenus.Main);
    }

    public static ApplicationMenu GetUserMenu(this HtmlHelper htmlHelper)
    {
        return htmlHelper.GetMenu(StandardMenus.User);
    }

    public static string ResolveMenuUrl(this HtmlHelper htmlHelper, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "#";
        }

        var value = url!.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            value == "#")
        {
            return value;
        }

        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        if (AbpCultureUrlHelper.TryGetRouteCulture(
                htmlHelper.ViewContext?.HttpContext,
                htmlHelper.ViewContext?.RequestContext?.RouteData,
                services,
                out var culture))
        {
            value = AbpCultureUrlHelper.PrefixUrl(value, culture);
        }

        return new UrlHelper(htmlHelper.ViewContext!.RequestContext).Content(value);
    }

    public static bool IsMenuActive(this HtmlHelper htmlHelper, ApplicationMenuItem? item)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        if (item == null)
        {
            return false;
        }

        var pageLayout = GetPageLayout(htmlHelper);
        var selectedMenuItem = pageLayout?.Content.MenuItemName;
        if (!string.IsNullOrWhiteSpace(selectedMenuItem) &&
            string.Equals(item.Name, selectedMenuItem, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (IsUrlActive(htmlHelper, item.Url))
        {
            return true;
        }

        return item.Items != null && item.Items.Any(child => htmlHelper.IsMenuActive(child));
    }

    private static IPageLayout? GetPageLayout(HtmlHelper htmlHelper)
    {
        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        return services?.GetService<IPageLayout>();
    }

    private static bool IsUrlActive(HtmlHelper htmlHelper, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var value = url!.Trim();
        if (value == "#" ||
            value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var resolved = htmlHelper.ResolveMenuUrl(value);
        var queryIndex = resolved.IndexOf('?');
        if (queryIndex >= 0)
        {
            resolved = resolved.Substring(0, queryIndex);
        }

        var hashIndex = resolved.IndexOf('#');
        if (hashIndex >= 0)
        {
            resolved = resolved.Substring(0, hashIndex);
        }

        var currentPath = NormalizePath(htmlHelper.ViewContext.HttpContext.Request.Path);
        var targetPath = NormalizePath(resolved);

        if (string.Equals(targetPath, "/", StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(currentPath, "/", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(currentPath, "/Home", StringComparison.OrdinalIgnoreCase) ||
                   currentPath.StartsWith("/Home/", StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(currentPath, targetPath, StringComparison.OrdinalIgnoreCase) ||
               currentPath.StartsWith(targetPath + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var normalized = path!.Trim();
        if (normalized.StartsWith("~/", StringComparison.Ordinal))
        {
            normalized = normalized.Substring(1);
        }

        if (!normalized.StartsWith("/", StringComparison.Ordinal))
        {
            normalized = "/" + normalized;
        }

        normalized = normalized.TrimEnd('/');
        return normalized.Length == 0 ? "/" : normalized;
    }
}
