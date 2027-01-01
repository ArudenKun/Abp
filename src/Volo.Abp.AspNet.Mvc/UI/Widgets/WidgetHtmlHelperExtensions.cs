using System;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.UI.Widgets;

/// <summary>
/// MVC 5 HtmlHelper equivalents of modern ABP's widget rendering helpers and widget
/// style/script components.
/// </summary>
public static class AbpWidgetHtmlHelperExtensions
{
    public static IHtmlString RenderWidget<TWidget>(
        this HtmlHelper htmlHelper,
        object? model = null)
        where TWidget : class
    {
        return RenderWidget(htmlHelper, typeof(TWidget), model);
    }

    public static IHtmlString RenderWidget(
        this HtmlHelper htmlHelper,
        Type widgetType,
        object? model = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNull(widgetType, nameof(widgetType));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(viewContext?.HttpContext);
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var options = services.GetRequiredService<IOptions<AbpWidgetOptions>>().Value;
        var widget = options.Widgets.Find(widgetType);
        if (widget == null && WidgetAttribute.IsWidget(widgetType))
        {
            widget = new WidgetDefinition(widgetType);
        }

        if (widget == null)
        {
            return AbpViewItemRenderHelper.Render(
                viewContext,
                services,
                services.GetRequiredService<IViewRenderer>(),
                partialViewName: null,
                widgetType,
                model
            );
        }

        return RenderWidgetCore(htmlHelper, viewContext, services, widget, model);
    }

    public static IHtmlString RenderWidget(
        this HtmlHelper htmlHelper,
        string name,
        object? model = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(name, nameof(name));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(viewContext?.HttpContext);
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var widget = services
            .GetRequiredService<IOptions<AbpWidgetOptions>>()
            .Value.Widgets.Find(name);
        if (widget == null)
        {
            throw new AbpException($"Widget '{name}' was not found.");
        }

        return RenderWidgetCore(htmlHelper, viewContext, services, widget, model);
    }

    public static IHtmlString AbpWidgetStyles(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(viewContext?.HttpContext);
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var builder = new StringBuilder();
        foreach (var widget in services.GetRequiredService<IPageWidgetManager>().GetAll())
        {
            foreach (var item in widget.Styles)
            {
                if (!string.IsNullOrWhiteSpace(item.Src))
                {
                    builder.Append(htmlHelper.AbpStyle(item.Src!).ToHtmlString());
                }
                else if (item.Type != null)
                {
                    builder.Append(htmlHelper.AbpStyle(item.Type).ToHtmlString());
                }
            }
        }

        return new HtmlString(builder.ToString());
    }

    public static IHtmlString AbpWidgetScripts(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(viewContext?.HttpContext);
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var builder = new StringBuilder();
        foreach (var widget in services.GetRequiredService<IPageWidgetManager>().GetAll())
        {
            foreach (var item in widget.Scripts)
            {
                if (!string.IsNullOrWhiteSpace(item.Src))
                {
                    builder.Append(htmlHelper.AbpScript(item.Src!).ToHtmlString());
                }
                else if (item.Type != null)
                {
                    builder.Append(htmlHelper.AbpScript(item.Type).ToHtmlString());
                }
            }
        }

        return new HtmlString(builder.ToString());
    }

    private static IHtmlString RenderWidgetCore(
        HtmlHelper htmlHelper,
        ViewContext viewContext,
        IServiceProvider services,
        WidgetDefinition widget,
        object? model)
    {
        var widgetManager = services.GetRequiredService<IWidgetManager>();
        if (!AsyncHelper.RunSync(() => widgetManager.IsGrantedAsync(widget)))
        {
            return new HtmlString(string.Empty);
        }

        services.GetRequiredService<IPageWidgetManager>().TryAdd(widget);

        var viewName = "~/Views/Shared/Components/" + widget.Name + "/Default.cshtml";
        var content = AbpViewItemRenderHelper.Render(
            viewContext,
            services,
            services.GetRequiredService<IViewRenderer>(),
            partialViewName: null,
            widget.ViewComponentType,
            model,
            defaultViewName: viewName
        );

        var builder = new StringBuilder();
        builder.Append("<div class=\"abp-widget-wrapper\" data-widget-name=\"");
        builder.Append(HttpUtility.HtmlAttributeEncode(widget.Name));
        builder.Append("\"");

        if (!string.IsNullOrWhiteSpace(widget.RefreshUrl))
        {
            builder.Append(" data-refresh-url=\"");
            builder.Append(HttpUtility.HtmlAttributeEncode(
                ResolveWidgetUrl(htmlHelper, widget.RefreshUrl!)
            ));
            builder.Append("\"");
        }

        if (widget.AutoInitialize)
        {
            builder.Append(" data-widget-auto-init=\"true\"");
        }

        builder.Append(">");
        builder.Append(content.ToHtmlString());
        builder.Append("</div>");
        return new HtmlString(builder.ToString());
    }

    private static string ResolveWidgetUrl(HtmlHelper htmlHelper, string url)
    {
        var value = url.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            value == "#")
        {
            return value;
        }

        var urlHelper = new UrlHelper(htmlHelper.ViewContext.RequestContext);
        if (value.StartsWith("~/", StringComparison.Ordinal))
        {
            return urlHelper.Content(value);
        }

        if (value.StartsWith("/", StringComparison.Ordinal))
        {
            return urlHelper.Content("~" + value);
        }

        return value;
    }
}
