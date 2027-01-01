using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.UI;

/// <summary>
/// MVC 5 HtmlHelper equivalents of modern ABP Bootstrap tag-helper components.
/// </summary>
public static class AbpHtmlHelperComponentExtensions
{
    public static IHtmlString AbpAlert(
        this HtmlHelper htmlHelper,
        string message,
        AbpAlertType type = AbpAlertType.Info,
        bool dismissible = false,
        string? heading = null)
    {
        var alert = new TagBuilder("div");
        alert.AddCssClass("alert");
        alert.AddCssClass("alert-" + ToCss(type.ToString()));
        alert.MergeAttribute("role", "alert");
        if (dismissible)
        {
            alert.AddCssClass("alert-dismissible");
            alert.AddCssClass("fade");
            alert.AddCssClass("show");
        }

        var content = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(heading))
        {
            var h = new TagBuilder("h4");
            h.AddCssClass("alert-heading");
            h.InnerHtml = Encode(heading);
            content.AppendLine(h.ToString());
        }

        content.Append(Encode(message));
        if (dismissible)
        {
            content.AppendLine(" <button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"alert\" aria-label=\"Close\"></button>");
        }

        alert.InnerHtml = content.ToString();
        return new HtmlString(alert.ToString());
    }

    public static IHtmlString AbpBadge(
        this HtmlHelper htmlHelper,
        string text,
        AbpBadgeType type = AbpBadgeType.Secondary,
        bool pill = false)
    {
        var badge = new TagBuilder("span");
        badge.AddCssClass("badge");
        badge.AddCssClass(pill ? "rounded-pill" : "rounded");
        badge.AddCssClass("bg-" + ToCss(type.ToString()));
        if (type == AbpBadgeType.Light || type == AbpBadgeType.Warning || type == AbpBadgeType.Info)
        {
            badge.AddCssClass("text-dark");
        }

        badge.InnerHtml = Encode(text);
        return new HtmlString(badge.ToString());
    }

    public static IHtmlString AbpAlertLink(
        this HtmlHelper htmlHelper,
        string text,
        string url,
        IDictionary<string, string>? htmlAttributes = null)
    {
        Check.NotNullOrWhiteSpace(url, nameof(url));

        var link = new TagBuilder("a");
        link.AddCssClass("alert-link");
        link.MergeAttribute("href", url);
        MergeAttributes(link, htmlAttributes);
        link.InnerHtml = Encode(text);
        return new HtmlString(link.ToString());
    }

    public static string AbpBorderClass(
        this HtmlHelper htmlHelper,
        AbpBorderType border)
    {
        return AbpBorderClass(border);
    }

    public static string AbpBorderClass(AbpBorderType border)
    {
        var value = border.ToString().ToLowerInvariant();
        var classes = new List<string>
        {
            "border" + GetBorderDirection(value) + (value.Contains("_0") ? "-0" : string.Empty)
        };

        foreach (var color in new[]
                 {
                     "primary", "secondary", "success", "danger", "warning", "info", "light", "dark", "white"
                 })
        {
            if (value.Contains(color))
            {
                classes.Add("border-" + color);
                break;
            }
        }

        return string.Join(" ", classes);
    }

    public static IHtmlString AbpBorder(
        this HtmlHelper htmlHelper,
        string? content,
        AbpBorderType border = AbpBorderType.Default,
        string tagName = "span",
        IDictionary<string, string>? htmlAttributes = null)
    {
        return RenderBorder(content, border, tagName, htmlAttributes);
    }

    public static IHtmlString AbpBorder(
        this HtmlHelper htmlHelper,
        AbpBorderType border,
        string? content = null,
        string tagName = "span",
        IDictionary<string, string>? htmlAttributes = null)
    {
        return RenderBorder(content, border, tagName, htmlAttributes);
    }

    private static IHtmlString RenderBorder(
        string? content,
        AbpBorderType border,
        string tagName,
        IDictionary<string, string>? htmlAttributes)
    {
        Check.NotNullOrWhiteSpace(tagName, nameof(tagName));

        var tag = new TagBuilder(tagName);
        foreach (var cssClass in AbpBorderClass(border).Split(
                     new[] { ' ' },
                     StringSplitOptions.RemoveEmptyEntries
                 ))
        {
            tag.AddCssClass(cssClass);
        }

        MergeAttributes(tag, htmlAttributes);
        tag.InnerHtml = Encode(content);
        return new HtmlString(tag.ToString());
    }

    private static string GetBorderDirection(string value)
    {
        if (value.Contains("top"))
        {
            return "-top";
        }

        if (value.Contains("right"))
        {
            return "-right";
        }

        if (value.Contains("left"))
        {
            return "-left";
        }

        if (value.Contains("bottom"))
        {
            return "-bottom";
        }

        return string.Empty;
    }

    public static IHtmlString AbpButton(
        this HtmlHelper htmlHelper,
        string text,
        AbpButtonType type = AbpButtonType.Primary,
        AbpButtonSize size = AbpButtonSize.Default,
        bool block = false,
        string? iconClass = null,
        bool disabled = false,
        IDictionary<string, string>? htmlAttributes = null,
        string? busyText = null)
    {
        var button = new TagBuilder("button");
        button.AddCssClass("btn");
        button.AddCssClass("btn-" + ToCss(type.ToString()));
        ApplyButtonSize(button, size, block);
        if (disabled)
        {
            button.MergeAttribute("disabled", "disabled");
        }

        if (!string.IsNullOrWhiteSpace(busyText))
        {
            button.MergeAttribute("data-busy-text", busyText);
        }

        button.MergeAttribute("type", "button", false);
        MergeAttributes(button, htmlAttributes);
        button.InnerHtml = BuildButtonContent(text, iconClass);
        return new HtmlString(button.ToString());
    }

    public static IHtmlString AbpLinkButton(
        this HtmlHelper htmlHelper,
        string text,
        string url,
        AbpButtonType type = AbpButtonType.Primary,
        AbpButtonSize size = AbpButtonSize.Default,
        bool block = false,
        string? iconClass = null,
        bool disabled = false,
        IDictionary<string, string>? htmlAttributes = null)
    {
        var link = new TagBuilder("a");
        link.AddCssClass("btn");
        link.AddCssClass("btn-" + ToCss(type.ToString()));
        ApplyButtonSize(link, size, block);
        if (disabled)
        {
            link.AddCssClass("disabled");
            link.MergeAttribute("aria-disabled", "true");
            link.MergeAttribute("tabindex", "-1");
        }
        else
        {
            link.MergeAttribute("href", url);
        }

        MergeAttributes(link, htmlAttributes);
        link.InnerHtml = BuildButtonContent(text, iconClass);
        return new HtmlString(link.ToString());
    }

    public static IHtmlString AbpProgressBar(
        this HtmlHelper htmlHelper,
        int percent,
        AbpProgressBarType type = AbpProgressBarType.Primary,
        bool striped = false,
        bool animated = false,
        bool showLabel = false,
        int? height = null)
    {
        var value = Math.Max(0, Math.Min(100, percent));
        var outer = new TagBuilder("div");
        outer.AddCssClass("progress");
        if (height.HasValue)
        {
            outer.MergeAttribute("style", "height:" + height.Value + "px");
        }

        var inner = new TagBuilder("div");
        inner.AddCssClass("progress-bar");
        inner.AddCssClass("bg-" + ToCss(type.ToString()));
        if (striped)
        {
            inner.AddCssClass("progress-bar-striped");
        }

        if (animated)
        {
            inner.AddCssClass("progress-bar-animated");
        }

        inner.MergeAttribute("role", "progressbar");
        inner.MergeAttribute("aria-valuenow", value.ToString());
        inner.MergeAttribute("aria-valuemin", "0");
        inner.MergeAttribute("aria-valuemax", "100");
        inner.MergeAttribute("style", "width:" + value + "%");
        inner.InnerHtml = showLabel ? Encode(value + "%") : string.Empty;
        outer.InnerHtml = inner.ToString();
        return new HtmlString(outer.ToString());
    }

    public static IHtmlString AbpBreadcrumb(
        this HtmlHelper htmlHelper,
        IEnumerable<AbpBreadcrumbItem> items)
    {
        var nav = new TagBuilder("nav");
        nav.MergeAttribute("aria-label", "breadcrumb");
        var list = new TagBuilder("ol");
        list.AddCssClass("breadcrumb");

        var content = new StringBuilder();
        foreach (var item in items ?? Enumerable.Empty<AbpBreadcrumbItem>())
        {
            var li = new TagBuilder("li");
            li.AddCssClass("breadcrumb-item");
            if (item.Active)
            {
                li.AddCssClass("active");
                li.MergeAttribute("aria-current", "page");
            }

            var itemContent = string.Empty;
            if (!string.IsNullOrWhiteSpace(item.Icon))
            {
                itemContent += "<i class=\"" + HttpUtility.HtmlAttributeEncode(item.Icon) + "\"></i> ";
            }

            itemContent += Encode(item.Text);
            if (!string.IsNullOrWhiteSpace(item.Url) && !item.Active)
            {
                var link = new TagBuilder("a");
                link.MergeAttribute("href", item.Url);
                link.InnerHtml = itemContent;
                li.InnerHtml = link.ToString();
            }
            else
            {
                li.InnerHtml = itemContent;
            }

            content.AppendLine(li.ToString());
        }

        list.InnerHtml = content.ToString();
        nav.InnerHtml = list.ToString();
        return new HtmlString(nav.ToString());
    }

    public static IHtmlString AbpPagination(
        this HtmlHelper htmlHelper,
        AbpPagerModel model)
    {
        Check.NotNull(model, nameof(model));

        var pageCount = Math.Max(1, model.PageCount);
        var currentPage = Math.Max(1, Math.Min(model.CurrentPage, pageCount));
        var maxLinks = Math.Max(1, model.MaxPageLinks);
        var start = Math.Max(1, currentPage - (maxLinks / 2));
        var end = Math.Min(pageCount, start + maxLinks - 1);
        start = Math.Max(1, end - maxLinks + 1);

        var nav = new TagBuilder("nav");
        nav.MergeAttribute("aria-label", "pagination");
        var ul = new TagBuilder("ul");
        ul.AddCssClass("pagination");
        var content = new StringBuilder();

        content.AppendLine(BuildPageItem("Previous", model.UrlFactory(Math.Max(1, currentPage - 1)), currentPage == 1, false));
        for (var page = start; page <= end; page++)
        {
            content.AppendLine(BuildPageItem(page.ToString(), model.UrlFactory(page), false, page == currentPage));
        }

        content.AppendLine(BuildPageItem("Next", model.UrlFactory(Math.Min(pageCount, currentPage + 1)), currentPage == pageCount, false));
        ul.InnerHtml = content.ToString();
        nav.InnerHtml = ul.ToString();
        return new HtmlString(nav.ToString());
    }

    public static IHtmlString AbpTooltip(
        this HtmlHelper htmlHelper,
        string text,
        string title,
        string placement = "top")
    {
        var span = new TagBuilder("span");
        span.MergeAttribute("data-bs-toggle", "tooltip");
        span.MergeAttribute("data-bs-placement", placement);
        span.MergeAttribute("title", title);
        span.InnerHtml = Encode(text);
        return new HtmlString(span.ToString());
    }

    public static IHtmlString AbpPopover(
        this HtmlHelper htmlHelper,
        string text,
        string title,
        string content,
        string placement = "top")
    {
        var span = new TagBuilder("span");
        span.MergeAttribute("data-bs-toggle", "popover");
        span.MergeAttribute("data-bs-placement", placement);
        span.MergeAttribute("title", title);
        span.MergeAttribute("data-bs-content", content);
        span.InnerHtml = Encode(text);
        return new HtmlString(span.ToString());
    }

    public static IHtmlString AbpBlockquote(
        this HtmlHelper htmlHelper,
        string text,
        string? footer = null)
    {
        var quote = new TagBuilder("blockquote");
        quote.AddCssClass("blockquote");
        var builder = new StringBuilder();
        builder.Append("<p>").Append(Encode(text)).Append("</p>");
        if (!string.IsNullOrWhiteSpace(footer))
        {
            builder.Append("<footer class=\"blockquote-footer\">").Append(Encode(footer)).Append("</footer>");
        }

        quote.InnerHtml = builder.ToString();
        return new HtmlString(quote.ToString());
    }

    public static AbpTabItem AbpTab(
        string title,
        IHtmlString? content = null,
        bool active = false,
        string? id = null)
    {
        return new AbpTabItem
        {
            Id = id ?? string.Empty,
            Title = title,
            Content = content,
            Active = active
        };
    }

    public static IHtmlString AbpTabs(
        this HtmlHelper htmlHelper,
        string id,
        IEnumerable<AbpTabItem> tabs,
        AbpTabStyle style = AbpTabStyle.Tabs)
    {
        Check.NotNullOrWhiteSpace(id, nameof(id));
        var tabList = (tabs ?? Enumerable.Empty<AbpTabItem>()).ToList();
        var nav = new TagBuilder("ul");
        nav.AddCssClass("nav");
        nav.AddCssClass(style == AbpTabStyle.Pills ? "nav-pills" : "nav-tabs");
        nav.MergeAttribute("role", "tablist");

        var navContent = new StringBuilder();
        var paneContent = new StringBuilder();
        var index = 0;
        foreach (var tab in tabList)
        {
            var tabId = string.IsNullOrWhiteSpace(tab.Id) ? id + "-tab-" + index : tab.Id;
            var paneId = tabId + "-pane";
            var active = tab.Active || (index == 0 && tabList.All(item => !item.Active));

            var li = new TagBuilder("li");
            li.AddCssClass("nav-item");
            li.MergeAttribute("role", "presentation");
            var button = new TagBuilder("button");
            button.AddCssClass("nav-link");
            if (active)
            {
                button.AddCssClass("active");
            }

            button.MergeAttribute("id", tabId);
            button.MergeAttribute("data-bs-toggle", "tab");
            button.MergeAttribute("data-bs-target", "#" + paneId);
            button.MergeAttribute("type", "button");
            button.MergeAttribute("role", "tab");
            button.MergeAttribute("aria-controls", paneId);
            button.MergeAttribute("aria-selected", active ? "true" : "false");
            button.InnerHtml = Encode(tab.Title);
            li.InnerHtml = button.ToString();
            navContent.AppendLine(li.ToString());

            var pane = new TagBuilder("div");
            pane.AddCssClass("tab-pane fade");
            if (active)
            {
                pane.AddCssClass("show");
                pane.AddCssClass("active");
            }

            pane.MergeAttribute("id", paneId);
            pane.MergeAttribute("role", "tabpanel");
            pane.MergeAttribute("aria-labelledby", tabId);
            pane.InnerHtml = tab.Content?.ToHtmlString() ?? string.Empty;
            paneContent.AppendLine(pane.ToString());
            index++;
        }

        nav.InnerHtml = navContent.ToString();
        return new HtmlString(nav.ToString() + Environment.NewLine + "<div class=\"tab-content\">" + Environment.NewLine + paneContent + "</div>");
    }

    public static IHtmlString AbpListGroup(
        this HtmlHelper htmlHelper,
        IEnumerable<AbpListItem> items,
        bool flush = false)
    {
        var list = new TagBuilder("div");
        list.AddCssClass("list-group");
        if (flush)
        {
            list.AddCssClass("list-group-flush");
        }

        var content = new StringBuilder();
        foreach (var item in items ?? Enumerable.Empty<AbpListItem>())
        {
            var tag = new TagBuilder(string.IsNullOrWhiteSpace(item.Url) ? "div" : "a");
            tag.AddCssClass("list-group-item");
            if (!string.IsNullOrWhiteSpace(item.Url))
            {
                tag.AddCssClass("list-group-item-action");
                tag.MergeAttribute("href", item.Url);
            }

            if (item.Active)
            {
                tag.AddCssClass("active");
                tag.MergeAttribute("aria-current", "true");
            }

            if (item.Disabled)
            {
                tag.AddCssClass("disabled");
            }

            var text = Encode(item.Text);
            if (!string.IsNullOrWhiteSpace(item.Badge))
            {
                text += " <span class=\"badge bg-secondary rounded-pill\">" + Encode(item.Badge) + "</span>";
            }

            tag.InnerHtml = text;
            content.AppendLine(tag.ToString());
        }

        list.InnerHtml = content.ToString();
        return new HtmlString(list.ToString());
    }

    public static IHtmlString AbpDropdown(
        this HtmlHelper htmlHelper,
        string text,
        IEnumerable<AbpDropdownItem> items,
        AbpButtonType type = AbpButtonType.Primary)
    {
        var wrapper = new TagBuilder("div");
        wrapper.AddCssClass("dropdown");
        var button = new TagBuilder("button");
        button.AddCssClass("btn");
        button.AddCssClass("btn-" + ToCss(type.ToString()));
        button.AddCssClass("dropdown-toggle");
        button.MergeAttribute("type", "button");
        button.MergeAttribute("data-bs-toggle", "dropdown");
        button.MergeAttribute("aria-expanded", "false");
        button.InnerHtml = Encode(text);

        var menu = new TagBuilder("div");
        menu.AddCssClass("dropdown-menu");
        var menuContent = new StringBuilder();
        foreach (var item in items ?? Enumerable.Empty<AbpDropdownItem>())
        {
            if (item.Divider)
            {
                menuContent.AppendLine("<div class=\"dropdown-divider\"></div>");
                continue;
            }

            if (item.Header)
            {
                menuContent.Append("<h6 class=\"dropdown-header\">").Append(Encode(item.Text)).AppendLine("</h6>");
                continue;
            }

            var entry = new TagBuilder("a");
            entry.AddCssClass("dropdown-item");
            if (item.Active)
            {
                entry.AddCssClass("active");
            }

            if (item.Disabled)
            {
                entry.AddCssClass("disabled");
                entry.MergeAttribute("aria-disabled", "true");
            }

            entry.MergeAttribute("href", string.IsNullOrWhiteSpace(item.Url) ? "#" : item.Url);
            var inner = string.Empty;
            if (!string.IsNullOrWhiteSpace(item.IconClass))
            {
                inner += "<i class=\"" + HttpUtility.HtmlAttributeEncode(item.IconClass) + "\"></i> ";
            }

            inner += Encode(item.Text);
            entry.InnerHtml = inner;
            menuContent.AppendLine(entry.ToString());
        }

        menu.InnerHtml = menuContent.ToString();
        wrapper.InnerHtml = button + Environment.NewLine + menu;
        return new HtmlString(wrapper.ToString());
    }

    public static IHtmlString AbpCollapse(
        this HtmlHelper htmlHelper,
        string id,
        string title,
        IHtmlString content,
        bool expanded = false)
    {
        var wrapper = new TagBuilder("div");
        wrapper.AddCssClass("accordion");
        wrapper.InnerHtml = AbpAccordionItem(htmlHelper, id, title, content, expanded).ToHtmlString();
        return new HtmlString(wrapper.ToString());
    }

    public static IHtmlString AbpAccordionItem(
        this HtmlHelper htmlHelper,
        string id,
        string title,
        IHtmlString content,
        bool expanded = false)
    {
        Check.NotNullOrWhiteSpace(id, nameof(id));
        var item = new TagBuilder("div");
        item.AddCssClass("accordion-item");
        var header = new TagBuilder("h2");
        header.AddCssClass("accordion-header");
        var button = new TagBuilder("button");
        button.AddCssClass("accordion-button");
        if (!expanded)
        {
            button.AddCssClass("collapsed");
        }

        button.MergeAttribute("type", "button");
        button.MergeAttribute("data-bs-toggle", "collapse");
        button.MergeAttribute("data-bs-target", "#" + id);
        button.MergeAttribute("aria-expanded", expanded ? "true" : "false");
        button.MergeAttribute("aria-controls", id);
        button.InnerHtml = Encode(title);
        header.InnerHtml = button.ToString();

        var collapse = new TagBuilder("div");
        collapse.AddCssClass("accordion-collapse collapse");
        if (expanded)
        {
            collapse.AddCssClass("show");
        }

        collapse.MergeAttribute("id", id);
        var body = new TagBuilder("div");
        body.AddCssClass("accordion-body");
        body.InnerHtml = content?.ToHtmlString() ?? string.Empty;
        collapse.InnerHtml = body.ToString();
        item.InnerHtml = header + Environment.NewLine + collapse;
        return new HtmlString(item.ToString());
    }

    public static IDisposable AbpAccordion(
        this HtmlHelper htmlHelper,
        AbpAccordionOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpAccordionOptions();
        var accordion = new TagBuilder("div");
        accordion.AddCssClass("accordion");
        if (options.Flush)
        {
            accordion.AddCssClass("accordion-flush");
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            accordion.AddCssClass(options.CssClass);
        }

        if (!string.IsNullOrWhiteSpace(options.Id))
        {
            accordion.MergeAttribute("id", options.Id);
        }

        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(accordion.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IHtmlString AbpFigure(
        this HtmlHelper htmlHelper,
        string imageUrl,
        string? caption = null,
        string? alt = null,
        string? cssClass = null)
    {
        Check.NotNullOrWhiteSpace(imageUrl, nameof(imageUrl));
        var figure = new TagBuilder("figure");
        figure.AddCssClass("figure");
        if (!string.IsNullOrWhiteSpace(cssClass))
        {
            figure.AddCssClass(cssClass);
        }

        var image = new TagBuilder("img");
        image.AddCssClass("figure-img");
        image.AddCssClass("img-fluid");
        image.MergeAttribute("src", imageUrl);
        image.MergeAttribute("alt", alt ?? string.Empty);

        var content = new StringBuilder();
        content.AppendLine(image.ToString(TagRenderMode.SelfClosing));
        if (!string.IsNullOrWhiteSpace(caption))
        {
            var captionTag = new TagBuilder("figcaption");
            captionTag.AddCssClass("figure-caption");
            captionTag.InnerHtml = Encode(caption);
            content.AppendLine(captionTag.ToString());
        }

        figure.InnerHtml = content.ToString();
        return new HtmlString(figure.ToString());
    }

    public static IDisposable AbpTable(
        this HtmlHelper htmlHelper,
        AbpTableOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpTableOptions();
        var writer = htmlHelper.ViewContext.Writer;
        var responsiveClass = GetTableResponsiveClass(options);
        if (!string.IsNullOrWhiteSpace(responsiveClass))
        {
            writer.Write("<div class=\"" + responsiveClass + "\">");
        }

        var table = new TagBuilder("table");
        table.AddCssClass("table");
        if (options.Striped)
        {
            table.AddCssClass("table-striped");
        }

        if (options.Hover)
        {
            table.AddCssClass("table-hover");
        }

        if (options.Bordered || options.BorderStyle == AbpTableBorderStyle.Bordered)
        {
            table.AddCssClass("table-bordered");
        }

        if (options.Borderless || options.BorderStyle == AbpTableBorderStyle.Borderless)
        {
            table.AddCssClass("table-borderless");
        }

        if (options.DarkTheme)
        {
            table.AddCssClass("table-dark");
        }

        if (options.Small)
        {
            table.AddCssClass("table-sm");
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            table.AddCssClass(options.CssClass);
        }

        writer.Write(table.ToString(TagRenderMode.StartTag));
        if (!string.IsNullOrWhiteSpace(options.Caption))
        {
            writer.Write("<caption>");
            writer.Write(Encode(options.Caption));
            writer.Write("</caption>");
        }

        if (options.Headers.Count > 0)
        {
            writer.Write("<thead><tr>");
            foreach (var header in options.Headers)
            {
                writer.Write("<th>");
                writer.Write(Encode(header));
                writer.Write("</th>");
            }

            writer.Write("</tr></thead>");
        }

        writer.Write("<tbody>");
        return new AbpHtmlContainer(() =>
        {
            writer.Write("</tbody></table>");
            if (!string.IsNullOrWhiteSpace(responsiveClass))
            {
                writer.Write("</div>");
            }
        });
    }

    private static string? GetTableResponsiveClass(AbpTableOptions options)
    {
        if (options.Responsive)
        {
            return "table-responsive";
        }

        if (options.ResponsiveSm)
        {
            return "table-responsive-sm";
        }

        if (options.ResponsiveMd)
        {
            return "table-responsive-md";
        }

        if (options.ResponsiveLg)
        {
            return "table-responsive-lg";
        }

        if (options.ResponsiveXl)
        {
            return "table-responsive-xl";
        }

        return null;
    }

    public static IDisposable AbpButtonGroup(
        this HtmlHelper htmlHelper,
        AbpButtonGroupOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpButtonGroupOptions();
        var group = new TagBuilder("div");
        group.AddCssClass("btn-group");
        if (options.Direction == AbpButtonGroupDirection.Vertical)
        {
            group.AddCssClass("btn-group-vertical");
        }

        if (options.Size == AbpButtonSize.Small)
        {
            group.AddCssClass("btn-group-sm");
        }
        else if (options.Size == AbpButtonSize.Large)
        {
            group.AddCssClass("btn-group-lg");
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            group.AddCssClass(options.CssClass);
        }

        group.MergeAttribute("role", "group");
        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(group.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IDisposable AbpButtonToolbar(
        this HtmlHelper htmlHelper,
        string? cssClass = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        var toolbar = new TagBuilder("div");
        toolbar.AddCssClass("btn-toolbar");
        if (!string.IsNullOrWhiteSpace(cssClass))
        {
            toolbar.AddCssClass(cssClass);
        }

        toolbar.MergeAttribute("role", "toolbar");
        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(toolbar.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IDisposable AbpNav(
        this HtmlHelper htmlHelper,
        AbpNavOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpNavOptions();
        var nav = new TagBuilder("ul");
        nav.AddCssClass("nav");
        nav.AddCssClass(options.Style == AbpTabStyle.Pills ? "nav-pills" : "nav-tabs");
        if (options.Vertical)
        {
            nav.AddCssClass("flex-column");
        }

        if (options.Fill)
        {
            nav.AddCssClass("nav-fill");
        }

        if (options.Justified)
        {
            nav.AddCssClass("nav-justified");
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            nav.AddCssClass(options.CssClass);
        }

        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(nav.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</ul>"));
    }

    public static IHtmlString AbpNavItem(
        this HtmlHelper htmlHelper,
        string text,
        string? url = null,
        bool active = false,
        bool disabled = false)
    {
        var item = new TagBuilder("li");
        item.AddCssClass("nav-item");
        item.MergeAttribute("role", "presentation");
        var link = new TagBuilder("a");
        link.AddCssClass("nav-link");
        if (active)
        {
            link.AddCssClass("active");
            link.MergeAttribute("aria-current", "page");
        }

        if (disabled)
        {
            link.AddCssClass("disabled");
            link.MergeAttribute("aria-disabled", "true");
            link.MergeAttribute("tabindex", "-1");
        }

        link.MergeAttribute("href", disabled ? "#" : (string.IsNullOrWhiteSpace(url) ? "#" : url));
        link.InnerHtml = Encode(text);
        item.InnerHtml = link.ToString();
        return new HtmlString(item.ToString());
    }

    public static IDisposable AbpNavbar(
        this HtmlHelper htmlHelper,
        AbpNavbarOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpNavbarOptions();
        var writer = htmlHelper.ViewContext.Writer;
        var nav = new TagBuilder("nav");
        nav.AddCssClass("navbar");
        nav.AddCssClass("navbar-expand-lg");
        nav.AddCssClass("navbar-light");
        nav.AddCssClass("bg-light");
        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            nav.AddCssClass(options.CssClass);
        }

        writer.Write(nav.ToString(TagRenderMode.StartTag));
        var container = new TagBuilder("div");
        container.AddCssClass(options.ContainerFluid ? "container-fluid" : "container");
        writer.Write(container.ToString(TagRenderMode.StartTag));

        if (!string.IsNullOrWhiteSpace(options.Brand))
        {
            var brand = new TagBuilder("a");
            brand.AddCssClass("navbar-brand");
            brand.MergeAttribute("href", string.IsNullOrWhiteSpace(options.BrandUrl) ? "#" : options.BrandUrl);
            brand.InnerHtml = Encode(options.Brand);
            writer.Write(brand.ToString());
        }

        var collapseId = options.Id + "-content";
        writer.Write(
            "<button class=\"navbar-toggler\" type=\"button\" data-bs-toggle=\"collapse\" " +
            "data-bs-target=\"#" + HttpUtility.HtmlAttributeEncode(collapseId) + "\" " +
            "aria-controls=\"" + HttpUtility.HtmlAttributeEncode(collapseId) + "\" " +
            "aria-expanded=\"false\" aria-label=\"" + HttpUtility.HtmlAttributeEncode(options.ToggleLabel ?? "Toggle navigation") + "\">" +
            "<span class=\"navbar-toggler-icon\"></span></button>"
        );
        writer.Write(
            "<div class=\"collapse navbar-collapse\" id=\"" +
            HttpUtility.HtmlAttributeEncode(collapseId) +
            "\">"
        );
        return new AbpHtmlContainer(() => writer.Write("</div></div></nav>"));
    }

    public static IDisposable AbpContainer(this HtmlHelper htmlHelper, bool fluid = false)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(fluid ? "<div class=\"container-fluid\">" : "<div class=\"container\">");
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IDisposable AbpRow(this HtmlHelper htmlHelper, string? cssClass = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        var row = new TagBuilder("div");
        row.AddCssClass("row");
        if (!string.IsNullOrWhiteSpace(cssClass))
        {
            row.AddCssClass(cssClass);
        }

        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(row.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IDisposable AbpColumn(
        this HtmlHelper htmlHelper,
        AbpColumnOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpColumnOptions();
        var column = new TagBuilder("div");
        var hasResponsive = options.Sm.HasValue || options.Md.HasValue ||
                            options.Lg.HasValue || options.Xl.HasValue || options.Xxl.HasValue;
        if (options.Xs.HasValue)
        {
            column.AddCssClass("col-" + options.Xs.Value.ToString());
        }
        else if (hasResponsive)
        {
            column.AddCssClass("col-12");
        }
        else
        {
            column.AddCssClass("col");
        }

        if (options.Sm.HasValue)
        {
            column.AddCssClass("col-sm-" + options.Sm.Value.ToString());
        }

        if (options.Md.HasValue)
        {
            column.AddCssClass("col-md-" + options.Md.Value.ToString());
        }

        if (options.Lg.HasValue)
        {
            column.AddCssClass("col-lg-" + options.Lg.Value.ToString());
        }

        if (options.Xl.HasValue)
        {
            column.AddCssClass("col-xl-" + options.Xl.Value.ToString());
        }

        if (options.Xxl.HasValue)
        {
            column.AddCssClass("col-xxl-" + options.Xxl.Value.ToString());
        }

        if (options.Offset.HasValue)
        {
            column.AddCssClass("offset-" + options.Offset.Value.ToString());
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            column.AddCssClass(options.CssClass);
        }

        var writer = htmlHelper.ViewContext.Writer;
        writer.Write(column.ToString(TagRenderMode.StartTag));
        return new AbpHtmlContainer(() => writer.Write("</div>"));
    }

    public static IHtmlString AbpCarousel(
        this HtmlHelper htmlHelper,
        string? id,
        IEnumerable<AbpCarouselItem> items,
        bool indicators = false,
        bool controls = false,
        bool crossfade = false)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        var list = (items ?? Enumerable.Empty<AbpCarouselItem>()).ToList();
        var carouselId = string.IsNullOrWhiteSpace(id)
            ? "C" + Guid.NewGuid().ToString("N")
            : id!;
        var hasActiveItem = list.Any(item => item.Active);
        var activeItems = list
            .Select((item, index) => item.Active || (!hasActiveItem && index == 0))
            .ToList();

        // Mirrors ABP's AbpCarouselTagHelper/AbpCarouselItemTagHelper output.
        var carousel = new TagBuilder("div");
        carousel.MergeAttribute("data-bs-ride", "carousel");
        carousel.MergeAttribute("id", carouselId);
        carousel.AddCssClass("carousel");
        carousel.AddCssClass("slide");
        if (crossfade)
        {
            carousel.AddCssClass("carousel-fade");
        }

        var content = new StringBuilder();
        if (indicators)
        {
            var indicatorList = new TagBuilder("ol");
            indicatorList.AddCssClass("carousel-indicators");
            var indicatorContent = new StringBuilder();
            for (var i = 0; i < list.Count; i++)
            {
                var indicator = new TagBuilder("li");
                indicator.MergeAttribute("data-bs-target", "#" + carouselId);
                indicator.MergeAttribute("data-bs-slide-to", i.ToString());
                if (activeItems[i])
                {
                    indicator.AddCssClass("active");
                }

                indicatorContent.AppendLine(indicator.ToString());
            }

            indicatorList.InnerHtml = indicatorContent.ToString();
            content.AppendLine(indicatorList.ToString());
        }

        var inner = new TagBuilder("div");
        inner.AddCssClass("carousel-inner");
        var innerContent = new StringBuilder();
        for (var i = 0; i < list.Count; i++)
        {
            var item = list[i];
            var slide = new TagBuilder("div");
            slide.AddCssClass("carousel-item");
            if (activeItems[i])
            {
                slide.AddCssClass("active");
            }

            var image = new TagBuilder("img");
            image.AddCssClass("d-block");
            image.AddCssClass("w-100");
            image.MergeAttribute("src", item.Src ?? string.Empty);
            image.MergeAttribute("alt", item.Alt ?? string.Empty);
            var slideContent = new StringBuilder();
            slideContent.AppendLine(image.ToString(TagRenderMode.SelfClosing));
            if (!string.IsNullOrWhiteSpace(item.Caption) || !string.IsNullOrWhiteSpace(item.CaptionTitle))
            {
                var caption = new TagBuilder("div");
                caption.AddCssClass("carousel-caption");
                caption.AddCssClass("d-none");
                caption.AddCssClass("d-md-block");

                var title = new TagBuilder("h5");
                title.InnerHtml = Encode(item.CaptionTitle ?? string.Empty);
                var paragraph = new TagBuilder("p");
                paragraph.InnerHtml = Encode(item.Caption ?? string.Empty);
                caption.InnerHtml = title.ToString() + Environment.NewLine + paragraph.ToString();
                slideContent.AppendLine(caption.ToString());
            }

            slide.InnerHtml = slideContent.ToString();
            innerContent.AppendLine(slide.ToString());
        }

        inner.InnerHtml = innerContent.ToString();
        content.AppendLine(inner.ToString());

        if (controls)
        {
            var prevAnchor = new TagBuilder("a");
            prevAnchor.AddCssClass("carousel-control-prev");
            prevAnchor.MergeAttribute("href", "#" + carouselId);
            prevAnchor.MergeAttribute("role", "button");
            prevAnchor.MergeAttribute("data-bs-slide", "prev");
            var prevIcon = new TagBuilder("span");
            prevIcon.AddCssClass("carousel-control-prev-icon");
            prevIcon.MergeAttribute("aria-hidden", "true");
            var prevText = new TagBuilder("span");
            prevText.AddCssClass("visually-hidden");
            prevText.InnerHtml = Encode("Previous");
            prevAnchor.InnerHtml = prevIcon.ToString() + Environment.NewLine + prevText.ToString();
            content.AppendLine(prevAnchor.ToString());

            var nextAnchor = new TagBuilder("a");
            nextAnchor.AddCssClass("carousel-control-next");
            nextAnchor.MergeAttribute("href", "#" + carouselId);
            nextAnchor.MergeAttribute("role", "button");
            nextAnchor.MergeAttribute("data-bs-slide", "next");
            var nextIcon = new TagBuilder("span");
            nextIcon.AddCssClass("carousel-control-next-icon");
            nextIcon.MergeAttribute("aria-hidden", "true");
            var nextText = new TagBuilder("span");
            nextText.AddCssClass("visually-hidden");
            nextText.InnerHtml = Encode("Next");
            nextAnchor.InnerHtml = nextIcon.ToString() + Environment.NewLine + nextText.ToString();
            content.AppendLine(nextAnchor.ToString());
        }

        carousel.InnerHtml = content.ToString();
        return new HtmlString(carousel.ToString());
    }

    public static IDisposable AbpCard(this HtmlHelper htmlHelper, AbpCardOptions? options = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        options ??= new AbpCardOptions();
        var writer = htmlHelper.ViewContext.Writer;
        var card = new TagBuilder("div");
        card.AddCssClass("card");
        if (options.AddMarginBottomClass)
        {
            card.AddCssClass("mb-3");
        }

        if (options.Background != AbpCardBackgroundType.Default)
        {
            card.AddCssClass("bg-" + options.Background.ToString().ToLowerInvariant());
        }

        if (options.TextColor != AbpCardTextColorType.Default)
        {
            card.AddCssClass("text-" + options.TextColor.ToString().ToLowerInvariant());
        }

        if (options.Border != AbpCardBorderColorType.Default)
        {
            card.AddCssClass("border-" + options.Border.ToString().ToLowerInvariant());
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            card.AddCssClass(options.CssClass);
        }

        writer.Write(card.ToString(TagRenderMode.StartTag));
        if (options.ShowHeader)
        {
            writer.Write("<div class=\"card-header\">");
            if (!string.IsNullOrWhiteSpace(options.HeaderHtml))
            {
                writer.Write(options.HeaderHtml);
            }
            else if (!string.IsNullOrWhiteSpace(options.Title))
            {
                writer.Write("<h5 class=\"card-title mb-0\">");
                writer.Write(Encode(options.Title));
                writer.Write("</h5>");
            }

            writer.Write("</div>");
        }

        writer.Write("<div class=\"card-body\">");
        return new AbpHtmlContainer(() =>
        {
            writer.Write("</div>");
            if (!string.IsNullOrWhiteSpace(options.FooterHtml))
            {
                writer.Write("<div class=\"card-footer\">");
                writer.Write(options.FooterHtml);
                writer.Write("</div>");
            }

            writer.Write("</div>");
        });
    }

    public static IDisposable AbpModal(this HtmlHelper htmlHelper, AbpModalOptions options)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(options, nameof(options));

        var writer = htmlHelper.ViewContext.Writer;
        var modal = new TagBuilder("div");
        modal.AddCssClass("modal");
        modal.AddCssClass("fade");
        modal.MergeAttribute("id", options.Id);
        modal.MergeAttribute("tabindex", "-1");
        modal.MergeAttribute("role", "dialog");
        modal.MergeAttribute("aria-hidden", "true");
        if (options.StaticBackdrop)
        {
            modal.MergeAttribute("data-bs-backdrop", "static");
        }

        if (!string.IsNullOrWhiteSpace(options.CssClass))
        {
            modal.AddCssClass(options.CssClass);
        }

        var dialog = new TagBuilder("div");
        dialog.AddCssClass("modal-dialog");
        dialog.MergeAttribute("role", "document");
        var sizeClass = GetModalSizeClass(options.Size);
        if (!string.IsNullOrWhiteSpace(sizeClass))
        {
            dialog.AddCssClass(sizeClass);
        }

        if (options.Centered)
        {
            dialog.AddCssClass("modal-dialog-centered");
        }

        if (options.Scrollable)
        {
            dialog.AddCssClass("modal-dialog-scrollable");
        }

        var content = new TagBuilder("div");
        content.AddCssClass("modal-content");
        writer.Write(modal.ToString(TagRenderMode.StartTag));
        writer.Write(dialog.ToString(TagRenderMode.StartTag));
        writer.Write(content.ToString(TagRenderMode.StartTag));

        if (options.ShowHeader)
        {
            writer.Write("<div class=\"modal-header\">");
            if (!string.IsNullOrWhiteSpace(options.Title))
            {
                var titleTag = new TagBuilder("h5");
                titleTag.AddCssClass("modal-title");
                titleTag.InnerHtml = Encode(options.Title);
                writer.Write(titleTag.ToString());
            }

            writer.Write("<button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"modal\" aria-label=\"Close\"></button>");
            writer.Write("</div>");
        }

        writer.Write("<div class=\"modal-body\">");
        return new AbpHtmlContainer(() =>
        {
            writer.Write("</div>");
            var hasButtons = options.Buttons != AbpModalButtons.None;
            if (!string.IsNullOrWhiteSpace(options.FooterHtml) || hasButtons)
            {
                var footer = new TagBuilder("div");
                footer.AddCssClass("modal-footer");
                if (options.ButtonAlignment != AbpModalButtonAlignment.Default)
                {
                    footer.AddCssClass(
                        "justify-content-" + options.ButtonAlignment.ToString().ToLowerInvariant()
                    );
                }

                var footerContent = new StringBuilder();
                if (hasButtons)
                {
                    footerContent.Append(BuildModalButtons(options));
                }

                if (!string.IsNullOrWhiteSpace(options.FooterHtml))
                {
                    footerContent.Append(options.FooterHtml);
                }

                footer.InnerHtml = footerContent.ToString();
                writer.Write(footer.ToString());
            }

            writer.Write("</div></div></div>");
        });
    }

    private static string GetModalSizeClass(AbpModalSize size)
    {
        switch (size)
        {
            case AbpModalSize.Small:
                return "modal-sm";
            case AbpModalSize.Large:
                return "modal-lg";
            case AbpModalSize.ExtraLarge:
                return "modal-xl";
            case AbpModalSize.Fullscreen:
                return "modal-fullscreen";
            case AbpModalSize.FullscreenSmDown:
                return "modal-fullscreen-sm-down";
            case AbpModalSize.FullscreenMdDown:
                return "modal-fullscreen-md-down";
            case AbpModalSize.FullscreenLgDown:
                return "modal-fullscreen-lg-down";
            case AbpModalSize.FullscreenXlDown:
                return "modal-fullscreen-xl-down";
            case AbpModalSize.FullscreenXxlDown:
                return "modal-fullscreen-xxl-down";
            default:
                return string.Empty;
        }
    }

    private static string BuildModalButtons(AbpModalOptions options)
    {
        var builder = new StringBuilder();
        var buttons = options.Buttons;

        if ((buttons & (AbpModalButtons.Cancel | AbpModalButtons.Close)) != 0)
        {
            var isClose = (buttons & AbpModalButtons.Close) != 0 &&
                          (buttons & AbpModalButtons.Cancel) == 0;
            var button = new TagBuilder("button");
            button.MergeAttribute("type", "button");
            button.MergeAttribute("data-bs-dismiss", "modal");
            button.AddCssClass("btn");
            button.AddCssClass(isClose ? "btn-secondary" : "btn-outline-secondary");
            button.InnerHtml = Encode(isClose ? options.CloseButtonText : options.CancelButtonText);
            builder.AppendLine(button.ToString());
        }

        if ((buttons & AbpModalButtons.Save) != 0)
        {
            var button = new TagBuilder("button");
            button.MergeAttribute("type", "submit");
            button.AddCssClass("btn");
            button.AddCssClass("btn-primary");
            button.InnerHtml = "<i class=\"fa fa-check\"></i> " + Encode(options.SaveButtonText);
            builder.AppendLine(button.ToString());
        }

        return builder.ToString();
    }

    private static string BuildPageItem(string text, string url, bool disabled, bool active)
    {
        var li = new TagBuilder("li");
        li.AddCssClass("page-item");
        if (disabled)
        {
            li.AddCssClass("disabled");
        }

        if (active)
        {
            li.AddCssClass("active");
        }

        var link = new TagBuilder("a");
        link.AddCssClass("page-link");
        link.MergeAttribute("href", url);
        if (disabled)
        {
            link.MergeAttribute("tabindex", "-1");
            link.MergeAttribute("aria-disabled", "true");
        }

        if (active)
        {
            link.MergeAttribute("aria-current", "page");
        }

        link.InnerHtml = Encode(text);
        li.InnerHtml = link.ToString();
        return li.ToString();
    }

    private static void ApplyButtonSize(TagBuilder tag, AbpButtonSize size, bool block)
    {
        if (size == AbpButtonSize.Small)
        {
            tag.AddCssClass("btn-sm");
        }
        else if (size == AbpButtonSize.Large)
        {
            tag.AddCssClass("btn-lg");
        }

        if (block)
        {
            tag.AddCssClass("w-100");
        }
    }

    private static string BuildButtonContent(string text, string? iconClass)
    {
        var content = string.Empty;
        if (!string.IsNullOrWhiteSpace(iconClass))
        {
            content += "<i class=\"" + HttpUtility.HtmlAttributeEncode(iconClass) + "\"></i> ";
        }

        return content + Encode(text);
    }

    private static void MergeAttributes(TagBuilder tag, IDictionary<string, string>? attributes)
    {
        if (attributes == null)
        {
            return;
        }

        foreach (var attribute in attributes)
        {
            tag.MergeAttribute(attribute.Key, attribute.Value, true);
        }
    }

    private static string ToCss(string value)
    {
        if (string.Equals(value, "Default", StringComparison.OrdinalIgnoreCase))
        {
            return "secondary";
        }

        return value.Replace("Outline", "outline-").ToLowerInvariant();
    }

    private static string Encode(string? value)
    {
        return HttpUtility.HtmlEncode(value ?? string.Empty);
    }

    private sealed class AbpHtmlContainer : IDisposable
    {
        private readonly Action _close;
        private bool _disposed;

        public AbpHtmlContainer(Action close)
        {
            _close = close;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _close();
        }
    }
}
