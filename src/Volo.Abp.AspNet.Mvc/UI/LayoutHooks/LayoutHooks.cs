using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Threading;
using Volo.Abp.AspNet.Mvc.UI;

namespace Volo.Abp.AspNet.Mvc.UI.LayoutHooks;

public static class LayoutHooks
{
    public static class Head
    {
        public const string First = "Head.First";
        public const string Last = "Head.Last";
    }

    public static class Body
    {
        public const string First = "Body.First";
        public const string Last = "Body.Last";
    }

    public static class PageContent
    {
        public const string First = "PageContent.First";
        public const string Last = "PageContent.Last";
    }
}

public class LayoutHookItem
{
    public Type? ComponentType { get; set; }

    public string? PartialViewName { get; set; }

    public object? Model { get; set; }

    public string? Layout { get; set; }

    public int Order { get; set; }
}

public class AbpLayoutHookOptions
{
    private readonly Dictionary<string, List<LayoutHookItem>> _items =
        new Dictionary<string, List<LayoutHookItem>>(StringComparer.OrdinalIgnoreCase);

    public virtual AbpLayoutHookOptions Add(
        string hookName,
        Type componentType,
        string? layout = null,
        int order = 0)
    {
        Check.NotNullOrWhiteSpace(hookName, nameof(hookName));
        Check.NotNull(componentType, nameof(componentType));

        GetOrCreateList(hookName).Add(new LayoutHookItem
        {
            ComponentType = componentType,
            Layout = layout,
            Order = order
        });

        return this;
    }

    public virtual AbpLayoutHookOptions Add(
        string hookName,
        string partialViewName,
        string? layout = null,
        object? model = null,
        int order = 0)
    {
        Check.NotNullOrWhiteSpace(hookName, nameof(hookName));
        Check.NotNullOrWhiteSpace(partialViewName, nameof(partialViewName));

        GetOrCreateList(hookName).Add(new LayoutHookItem
        {
            PartialViewName = partialViewName,
            Model = model,
            Layout = layout,
            Order = order
        });

        return this;
    }

    public virtual IReadOnlyList<LayoutHookItem> GetItems(string hookName, string? layout = null)
    {
        if (!_items.TryGetValue(hookName, out var items))
        {
            return Array.Empty<LayoutHookItem>();
        }

        return items
            .Where(item =>
                string.IsNullOrWhiteSpace(item.Layout) ||
                string.IsNullOrWhiteSpace(layout) ||
                string.Equals(item.Layout, layout, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.Order)
            .ToList();
    }

    private List<LayoutHookItem> GetOrCreateList(string hookName)
    {
        if (!_items.TryGetValue(hookName, out var items))
        {
            items = new List<LayoutHookItem>();
            _items[hookName] = items;
        }

        return items;
    }
}

public interface ILayoutHookManager
{
    IReadOnlyList<LayoutHookItem> GetItems(string hookName, string? layout = null);
}

public class LayoutHookManager : ILayoutHookManager
{
    protected AbpLayoutHookOptions Options { get; }

    public LayoutHookManager(IOptions<AbpLayoutHookOptions> options)
    {
        Options = options.Value;
    }

    public virtual IReadOnlyList<LayoutHookItem> GetItems(string hookName, string? layout = null)
    {
        return Options.GetItems(hookName, layout);
    }
}

public static class AbpLayoutHookHtmlHelperExtensions
{
    public static IHtmlString AbpLayoutHook(
        this HtmlHelper htmlHelper,
        string hookName,
        string? layout = null)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(hookName, nameof(hookName));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            viewContext?.HttpContext
        );
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var manager = services.GetRequiredService<ILayoutHookManager>();
        var viewRenderer = services.GetRequiredService<IViewRenderer>();
        var items = manager.GetItems(hookName, layout);

        var builder = new StringBuilder();
        foreach (var item in items)
        {
            builder.Append(
                AbpViewItemRenderHelper.Render(
                    viewContext,
                    services,
                    viewRenderer,
                    item.PartialViewName,
                    item.ComponentType,
                    item.Model
                ).ToHtmlString()
            );
        }

        return new HtmlString(builder.ToString());
    }
}
