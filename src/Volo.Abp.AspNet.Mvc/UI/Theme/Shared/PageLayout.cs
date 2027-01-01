using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.UI;

namespace Volo.Abp.AspNet.Mvc.UI.Theme.Shared;

public interface IPageLayout
{
    PageLayoutContent Content { get; }
}

public class PageLayout : IPageLayout
{
    public PageLayoutContent Content { get; } = new PageLayoutContent();
}

public class PageLayoutContent
{
    public string? Title { get; set; }

    public String? MenuItemName { get; set; }

    public BreadCrumb BreadCrumb { get; } = new BreadCrumb();
}

public class BreadCrumb
{
    public bool ShowHome { get; set; } = true;

    public bool ShowCurrent { get; set; } = true;

    public List<BreadCrumbItem> Items { get; } = new List<BreadCrumbItem>();

    public BreadCrumb Add(string text, string? url = null, string? icon = null)
    {
        Items.Add(new BreadCrumbItem
        {
            Text = text,
            Url = url,
            Icon = icon
        });
        return this;
    }
}

public class BreadCrumbItem
{
    public string Text { get; set; } = string.Empty;

    public string? Url { get; set; }

    public string? Icon { get; set; }
}

public static class PageLayoutHtmlHelperExtensions
{
    public static IPageLayout GetPageLayout(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            htmlHelper.ViewContext?.HttpContext
        );
        return services?.GetService<IPageLayout>() ?? new PageLayout();
    }

    public static string? GetPageLayoutTitle(this HtmlHelper htmlHelper, string? fallbackTitle = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var pageLayout = htmlHelper.GetPageLayout();
        return !string.IsNullOrWhiteSpace(pageLayout.Content.Title)
            ? pageLayout.Content.Title
            : fallbackTitle;
    }

    public static IHtmlString AbpPageBreadcrumb(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var pageLayout = htmlHelper.GetPageLayout();
        if (pageLayout.Content.BreadCrumb.Items.Count == 0)
        {
            return new HtmlString(string.Empty);
        }

        var breadCrumb = pageLayout.Content.BreadCrumb;
        var items = new List<AbpBreadcrumbItem>();
        if (breadCrumb.ShowHome)
        {
            var homeUrl = "~/";
            var homeServices = AbpMvcRequestServicesHelper.GetRequestServices(
                htmlHelper.ViewContext?.HttpContext
            );
            if (AbpCultureUrlHelper.TryGetRouteCulture(
                    htmlHelper.ViewContext?.HttpContext,
                    htmlHelper.ViewContext?.RequestContext?.RouteData,
                    homeServices,
                    out var homeCulture))
            {
                homeUrl = AbpCultureUrlHelper.PrefixUrl(homeUrl, homeCulture);
            }

            items.Add(new AbpBreadcrumbItem
            {
                Text = "Home",
                Url = new UrlHelper(htmlHelper.ViewContext!.RequestContext).Content(homeUrl)
            });
        }

        foreach (var item in breadCrumb.Items)
        {
            items.Add(new AbpBreadcrumbItem
            {
                Text = item.Text,
                Url = ResolveUrl(htmlHelper, item.Url),
                Icon = item.Icon
            });
        }

        var currentTitle = !string.IsNullOrWhiteSpace(pageLayout.Content.Title)
            ? pageLayout.Content.Title
            : htmlHelper.ViewData?["Title"] as string;
        if (breadCrumb.ShowCurrent && !string.IsNullOrWhiteSpace(currentTitle))
        {
            items.Add(new AbpBreadcrumbItem
            {
                Text = currentTitle!,
                Active = true
            });
        }

        return htmlHelper.AbpBreadcrumb(items);
    }

    private static string? ResolveUrl(HtmlHelper htmlHelper, string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return url;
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
}
