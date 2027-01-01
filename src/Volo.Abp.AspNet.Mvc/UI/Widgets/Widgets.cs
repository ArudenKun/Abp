using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Mvc.UI.Widgets;

[AttributeUsage(AttributeTargets.Class)]
public class WidgetAttribute : Attribute
{
    public Type[]? StyleTypes { get; set; }

    public string[]? StyleFiles { get; set; }

    public Type[]? ScriptTypes { get; set; }

    public string[]? ScriptFiles { get; set; }

    public string? DisplayName { get; set; }

    public Type? DisplayNameResource { get; set; }

    public string[]? RequiredPolicies { get; set; }

    public bool RequiresAuthentication { get; set; }

    public string? RefreshUrl { get; set; }

    public bool AutoInitialize { get; set; }

    public static bool IsWidget(Type type)
    {
        Check.NotNull(type, nameof(type));

        return type.IsClass &&
               !type.IsAbstract &&
               type.IsDefined(typeof(WidgetAttribute), inherit: true);
    }

    public static WidgetAttribute Get(Type widgetType)
    {
        Check.NotNull(widgetType, nameof(widgetType));

        return widgetType.GetCustomAttribute<WidgetAttribute>(inherit: true)
               ?? throw new AbpException(
                   $"Given type '{widgetType.AssemblyQualifiedName}' does not declare a {typeof(WidgetAttribute).AssemblyQualifiedName}."
               );
    }
}

public class WidgetResourceItem
{
    public string? Src { get; }

    public Type? Type { get; }

    public WidgetResourceItem(string src)
    {
        Src = Check.NotNullOrWhiteSpace(src, nameof(src));
    }

    public WidgetResourceItem(Type type)
    {
        Type = Check.NotNull(type, nameof(type));
    }
}

public class WidgetDimensions
{
    public int Width { get; }

    public int Height { get; }

    public WidgetDimensions(int width, int height)
    {
        Width = width;
        Height = height;
    }
}

public class WidgetDefinition
{
    public string Name { get; }

    public WidgetAttribute WidgetAttribute { get; }

    public ILocalizableString DisplayName { get; set; }

    public Type ViewComponentType { get; }

    /// <summary>
    /// MVC 5 name for <see cref="ViewComponentType"/>.
    /// </summary>
    public Type WidgetType => ViewComponentType;

    public List<string> RequiredPolicies { get; }

    public bool RequiresAuthentication { get; set; }

    public List<WidgetResourceItem> Styles { get; }

    public List<WidgetResourceItem> Scripts { get; }

    public string? RefreshUrl { get; set; }

    public bool AutoInitialize { get; set; }

    public WidgetDefinition(
        Type viewComponentType,
        ILocalizableString? displayName = null)
    {
        ViewComponentType = Check.NotNull(viewComponentType, nameof(viewComponentType));

        WidgetAttribute = WidgetAttribute.Get(viewComponentType);
        Name = GetWidgetName(viewComponentType);
        DisplayName = displayName ?? GetDisplayName(WidgetAttribute, Name);
        RequiredPolicies = GetRequiredPolicies(WidgetAttribute);
        RequiresAuthentication = WidgetAttribute.RequiresAuthentication;
        Styles = GetStyles(WidgetAttribute);
        Scripts = GetScripts(WidgetAttribute);
        RefreshUrl = WidgetAttribute.RefreshUrl;
        AutoInitialize = WidgetAttribute.AutoInitialize;
    }

    public WidgetDefinition WithRequiredPolicies(params string[] policyNames)
    {
        if (policyNames != null)
        {
            foreach (var policyName in policyNames)
            {
                if (!string.IsNullOrWhiteSpace(policyName) &&
                    !RequiredPolicies.Contains(policyName))
                {
                    RequiredPolicies.Add(policyName);
                }
            }
        }

        return this;
    }

    public WidgetDefinition WithRequiresAuthentication(bool value = true)
    {
        RequiresAuthentication = value;
        return this;
    }

    public WidgetDefinition WithStyles(params string[] files)
    {
        return WithResources(Styles, files);
    }

    public WidgetDefinition WithStyles(params Type[] bundleContributorTypes)
    {
        return WithResources(Styles, bundleContributorTypes);
    }

    public WidgetDefinition WithScripts(params string[] files)
    {
        return WithResources(Scripts, files);
    }

    public WidgetDefinition WithScripts(params Type[] bundleContributorTypes)
    {
        return WithResources(Scripts, bundleContributorTypes);
    }

    public WidgetDefinition WithRefreshUrl(string refreshUrl)
    {
        RefreshUrl = refreshUrl;
        return this;
    }

    public WidgetDefinition WithAutoInitialize(bool value = true)
    {
        AutoInitialize = value;
        return this;
    }

    private WidgetDefinition WithResources(
        List<WidgetResourceItem> resourceItems,
        string[]? files)
    {
        if (files == null)
        {
            return this;
        }

        foreach (var file in files)
        {
            if (!string.IsNullOrWhiteSpace(file))
            {
                resourceItems.Add(new WidgetResourceItem(file));
            }
        }

        return this;
    }

    private WidgetDefinition WithResources(
        List<WidgetResourceItem> resourceItems,
        Type[]? bundleContributorTypes)
    {
        if (bundleContributorTypes == null)
        {
            return this;
        }

        foreach (var bundleContributorType in bundleContributorTypes)
        {
            if (bundleContributorType != null)
            {
                resourceItems.Add(new WidgetResourceItem(bundleContributorType));
            }
        }

        return this;
    }

    private static List<WidgetResourceItem> GetStyles(WidgetAttribute widgetAttribute)
    {
        var styles = new List<WidgetResourceItem>();

        if (widgetAttribute.StyleTypes != null)
        {
            styles.AddRange(widgetAttribute.StyleTypes.Select(type => new WidgetResourceItem(type)));
        }

        if (widgetAttribute.StyleFiles != null)
        {
            styles.AddRange(widgetAttribute.StyleFiles
                .Where(src => !string.IsNullOrWhiteSpace(src))
                .Select(src => new WidgetResourceItem(src)));
        }

        return styles;
    }

    private static List<WidgetResourceItem> GetScripts(WidgetAttribute widgetAttribute)
    {
        var scripts = new List<WidgetResourceItem>();

        if (widgetAttribute.ScriptTypes != null)
        {
            scripts.AddRange(widgetAttribute.ScriptTypes.Select(type => new WidgetResourceItem(type)));
        }

        if (widgetAttribute.ScriptFiles != null)
        {
            scripts.AddRange(widgetAttribute.ScriptFiles
                .Where(src => !string.IsNullOrWhiteSpace(src))
                .Select(src => new WidgetResourceItem(src)));
        }

        return scripts;
    }

    private static List<string> GetRequiredPolicies(WidgetAttribute widgetAttribute)
    {
        return widgetAttribute.RequiredPolicies?
            .Where(policy => !string.IsNullOrWhiteSpace(policy))
            .ToList() ?? new List<string>();
    }

    private static string GetWidgetName(Type widgetType)
    {
        var name = widgetType.Name;

        if (name.Length > "ViewComponent".Length &&
            name.EndsWith("ViewComponent", StringComparison.Ordinal))
        {
            return name.Substring(0, name.Length - "ViewComponent".Length);
        }

        if (name.Length > "Widget".Length &&
            name.EndsWith("Widget", StringComparison.Ordinal))
        {
            return name.Substring(0, name.Length - "Widget".Length);
        }

        return name;
    }

    private static ILocalizableString GetDisplayName(
        WidgetAttribute widgetAttribute,
        string widgetName)
    {
        if (widgetAttribute.DisplayName == null)
        {
            return new FixedLocalizableString(widgetName);
        }

        if (widgetAttribute.DisplayNameResource == null)
        {
            return new FixedLocalizableString(widgetAttribute.DisplayName);
        }

        return new LocalizableString(
            widgetAttribute.DisplayNameResource,
            widgetAttribute.DisplayName
        );
    }
}

public class WidgetDefinitionCollection
{
    private readonly Dictionary<string, WidgetDefinition> _widgetsByName =
        new Dictionary<string, WidgetDefinition>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<Type, WidgetDefinition> _widgetsByType =
        new Dictionary<Type, WidgetDefinition>();

    public void Add(WidgetDefinition widget)
    {
        Check.NotNull(widget, nameof(widget));

        if (_widgetsByType.TryGetValue(widget.ViewComponentType, out var existingByType) &&
            !string.Equals(existingByType.Name, widget.Name, StringComparison.OrdinalIgnoreCase))
        {
            _widgetsByName.Remove(existingByType.Name);
        }

        if (_widgetsByName.TryGetValue(widget.Name, out var existingByName) &&
            existingByName.ViewComponentType != widget.ViewComponentType)
        {
            _widgetsByType.Remove(existingByName.ViewComponentType);
        }

        _widgetsByName[widget.Name] = widget;
        _widgetsByType[widget.ViewComponentType] = widget;
    }

    public WidgetDefinition Add<TViewComponent>(
        ILocalizableString? displayName = null)
    {
        return Add(typeof(TViewComponent), displayName);
    }

    public WidgetDefinition Add(
        Type viewComponentType,
        ILocalizableString? displayName = null)
    {
        var widget = new WidgetDefinition(viewComponentType, displayName);
        Add(widget);
        return widget;
    }

    public WidgetDefinition? Find(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return _widgetsByName.TryGetValue(name, out var widget) ? widget : null;
    }

    public WidgetDefinition? Find<TViewComponent>()
    {
        return Find(typeof(TViewComponent));
    }

    public WidgetDefinition? Find(Type viewComponentType)
    {
        Check.NotNull(viewComponentType, nameof(viewComponentType));

        return _widgetsByType.TryGetValue(viewComponentType, out var widget) ? widget : null;
    }

    public IReadOnlyCollection<WidgetDefinition> GetAll()
    {
        return _widgetsByName.Values.ToImmutableArray();
    }
}

public class AbpWidgetOptions
{
    public WidgetDefinitionCollection Widgets { get; }

    public AbpWidgetOptions()
    {
        Widgets = new WidgetDefinitionCollection();
    }
}

public interface IPageWidgetManager
{
    bool TryAdd(WidgetDefinition widget);

    IReadOnlyList<WidgetDefinition> GetAll();
}

public class PageWidgetManager : IPageWidgetManager
{
    private readonly object _sync = new object();
    private readonly List<WidgetDefinition> _widgets = new List<WidgetDefinition>();

    public virtual bool TryAdd(WidgetDefinition widget)
    {
        Check.NotNull(widget, nameof(widget));

        lock (_sync)
        {
            if (_widgets.Any(item =>
                    item.ViewComponentType == widget.ViewComponentType ||
                    string.Equals(item.Name, widget.Name, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            _widgets.Add(widget);
            return true;
        }
    }

    public virtual IReadOnlyList<WidgetDefinition> GetAll()
    {
        lock (_sync)
        {
            return _widgets.ToList();
        }
    }
}

public interface IWidgetManager : ITransientDependency
{
    Task<bool> IsGrantedAsync(Type widgetComponentType);

    Task<bool> IsGrantedAsync(string name);

    Task<bool> IsGrantedAsync(WidgetDefinition widget);
}

public class WidgetManager : IWidgetManager
{
    protected AbpWidgetOptions Options { get; }

    protected IPermissionChecker PermissionChecker { get; }

    protected ICurrentUser CurrentUser { get; }

    public WidgetManager(
        IOptions<AbpWidgetOptions> widgetOptions,
        IPermissionChecker permissionChecker,
        ICurrentUser currentUser)
    {
        Options = widgetOptions.Value;
        PermissionChecker = permissionChecker;
        CurrentUser = currentUser;
    }

    public virtual async Task<bool> IsGrantedAsync(Type widgetComponentType)
    {
        Check.NotNull(widgetComponentType, nameof(widgetComponentType));

        var widget = Options.Widgets.Find(widgetComponentType);
        return await IsGrantedAsyncInternal(widget, widgetComponentType.FullName ?? widgetComponentType.Name);
    }

    public virtual async Task<bool> IsGrantedAsync(string name)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));

        var widget = Options.Widgets.Find(name);
        return await IsGrantedAsyncInternal(widget, name);
    }

    public virtual Task<bool> IsGrantedAsync(WidgetDefinition widget)
    {
        Check.NotNull(widget, nameof(widget));

        return IsGrantedAsyncInternal(widget, widget.Name);
    }

    protected virtual async Task<bool> IsGrantedAsyncInternal(
        WidgetDefinition? widget,
        string wantedWidgetName)
    {
        if (widget == null)
        {
            throw new ArgumentNullException(wantedWidgetName);
        }

        if (widget.RequiredPolicies.Any())
        {
            foreach (var requiredPolicy in widget.RequiredPolicies)
            {
                if (!await PermissionChecker.IsGrantedAsync(requiredPolicy))
                {
                    return false;
                }
            }

            return true;
        }

        if (widget.RequiresAuthentication && !CurrentUser.IsAuthenticated)
        {
            return false;
        }

        return true;
    }
}

/// <summary>
/// MVC 5 base class for server-side widgets. Widgets are classes decorated with
/// <see cref="WidgetAttribute"/> and can render themselves or a convention partial view at
/// <c>~/Views/Shared/Components/{WidgetName}/Default.cshtml</c>.
/// </summary>
public abstract class AbpWidget : IAbpViewItemRenderer, ITransientDependency
{
    public abstract Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context);

    protected virtual IHtmlString RenderPartial(
        AbpViewItemRenderContext context,
        string viewName,
        object? model = null)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNullOrWhiteSpace(viewName, nameof(viewName));

        var viewRenderer = context.ServiceProvider.GetRequiredService<IViewRenderer>();
        return viewRenderer.RenderPartial(
            context.ViewContext,
            viewName,
            model ?? context.Model
        );
    }
}
