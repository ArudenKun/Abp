using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.SimpleStateChecking;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.UI.Toolbars;

public static class StandardToolbars
{
    public const string Main = "Main";
}

public class Toolbar
{
    public string Name { get; }

    public List<ToolbarItem> Items { get; } = new List<ToolbarItem>();

    public Toolbar(string name)
    {
        Name = name;
    }
}

public class ToolbarItem : IHasSimpleStateCheckers<ToolbarItem>
{
    public List<ISimpleStateChecker<ToolbarItem>> StateCheckers { get; } = new List<ISimpleStateChecker<ToolbarItem>>();

    public string? Name { get; set; }

    public Type? ComponentType { get; set; }

    public string? PartialViewName { get; set; }

    public object? Model { get; set; }

    public int Order { get; set; }

    public List<string> RequiredPermissions { get; } = new List<string>();

    public bool RequireAllPermissions { get; set; } = true;

    public ToolbarItem()
    {
    }

    public ToolbarItem(Type componentType)
    {
        ComponentType = Check.NotNull(componentType, nameof(componentType));
    }

    public ToolbarItem(string partialViewName, object? model = null)
    {
        PartialViewName = Check.NotNullOrWhiteSpace(partialViewName, nameof(partialViewName));
        Model = model;
    }
}

public static class ToolbarItemExtensions
{
    public static ToolbarItem RequirePermissions(
        this ToolbarItem item,
        params string[] permissions)
    {
        return item.RequirePermissions(requireAll: true, permissions);
    }

    public static ToolbarItem RequirePermissions(
        this ToolbarItem item,
        bool requireAll,
        params string[] permissions)
    {
        Check.NotNull(item, nameof(item));

        item.RequireAllPermissions = requireAll;
        if (permissions != null)
        {
            foreach (var permission in permissions)
            {
                if (!string.IsNullOrWhiteSpace(permission) &&
                    !item.RequiredPermissions.Contains(permission))
                {
                    item.RequiredPermissions.Add(permission);
                }
            }
        }

        item.StateCheckers.RemoveAll(checker =>
            checker is RequirePermissionsSimpleStateChecker<ToolbarItem>
        );
        PermissionSimpleStateCheckerExtensions.RequirePermissions(
            item,
            requireAll,
            item.RequiredPermissions.ToArray()
        );

        return item;
    }

    public static ToolbarItem RequireAuthenticated(this ToolbarItem item)
    {
        return PermissionSimpleStateCheckerExtensions.RequireAuthenticated(item);
    }

    public static ToolbarItem RequireFeatures(
        this ToolbarItem item,
        params string[] features)
    {
        return FeatureSimpleStateCheckerExtensions.RequireFeatures(item, features);
    }

    public static ToolbarItem RequireFeatures(
        this ToolbarItem item,
        bool requiresAll,
        params string[] features)
    {
        return FeatureSimpleStateCheckerExtensions.RequireFeatures(item, requiresAll, features);
    }

    public static ToolbarItem RequireGlobalFeatures(
        this ToolbarItem item,
        params Type[] features)
    {
        return GlobalFeatureSimpleStateCheckerExtensions.RequireGlobalFeatures(item, features);
    }

    public static ToolbarItem RequireGlobalFeatures(
        this ToolbarItem item,
        bool requiresAll,
        params Type[] features)
    {
        return GlobalFeatureSimpleStateCheckerExtensions.RequireGlobalFeatures(item, requiresAll, features);
    }
}

public interface IToolbarConfigurationContext
{
    Toolbar Toolbar { get; }

    IServiceProvider ServiceProvider { get; }

    Task<bool> IsGrantedAsync(string permissionName);
}

public interface IToolbarContributor
{
    Task ConfigureToolbarAsync(IToolbarConfigurationContext context);
}

public class AbpToolbarOptions
{
    public List<IToolbarContributor> Contributors { get; } = new List<IToolbarContributor>();
}

public interface IToolbarManager
{
    Task<Toolbar> GetToolbarAsync(string name);
}

public class ToolbarManager : IToolbarManager
{
    protected AbpToolbarOptions Options { get; }
    protected IServiceProvider ServiceProvider { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected ISimpleStateCheckerManager<ToolbarItem> SimpleStateCheckerManager { get; }

    public ToolbarManager(
        Microsoft.Extensions.Options.IOptions<AbpToolbarOptions> options,
        IServiceProvider serviceProvider,
        IPermissionChecker permissionChecker,
        ISimpleStateCheckerManager<ToolbarItem> simpleStateCheckerManager)
    {
        Options = options.Value;
        ServiceProvider = serviceProvider;
        PermissionChecker = permissionChecker;
        SimpleStateCheckerManager = simpleStateCheckerManager;
    }

    public virtual async Task<Toolbar> GetToolbarAsync(string name)
    {
        Check.NotNullOrWhiteSpace(name, nameof(name));

        var toolbar = new Toolbar(name);
        var context = new ToolbarConfigurationContext(
            toolbar,
            ServiceProvider,
            PermissionChecker
        );

        foreach (var contributor in Options.Contributors)
        {
            await contributor.ConfigureToolbarAsync(context);
        }

        var visibleItems = new List<ToolbarItem>();
        foreach (var item in toolbar.Items)
        {
            if (await IsItemAllowedAsync(item))
            {
                visibleItems.Add(item);
            }
        }

        toolbar.Items.Clear();
        toolbar.Items.AddRange(visibleItems.OrderBy(item => item.Order));
        return toolbar;
    }

    protected virtual Task<bool> IsItemAllowedAsync(ToolbarItem item)
    {
        return SimpleStateCheckerManager.IsEnabledAsync(item);
    }

    private sealed class ToolbarConfigurationContext : IToolbarConfigurationContext
    {
        public Toolbar Toolbar { get; }

        public IServiceProvider ServiceProvider { get; }

        private readonly IPermissionChecker _permissionChecker;

        public ToolbarConfigurationContext(
            Toolbar toolbar,
            IServiceProvider serviceProvider,
            IPermissionChecker permissionChecker)
        {
            Toolbar = toolbar;
            ServiceProvider = serviceProvider;
            _permissionChecker = permissionChecker;
        }

        public Task<bool> IsGrantedAsync(string permissionName)
        {
            return _permissionChecker.IsGrantedAsync(permissionName);
        }
    }
}

public static class AbpToolbarHtmlHelperExtensions
{
    public static IHtmlString AbpToolbar(
        this HtmlHelper htmlHelper,
        string name = StandardToolbars.Main)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));
        Check.NotNullOrWhiteSpace(name, nameof(name));

        var viewContext = htmlHelper.ViewContext;
        var services = AbpMvcRequestServicesHelper.GetRequestServices(
            viewContext?.HttpContext
        );
        if (viewContext == null || services == null)
        {
            return new HtmlString(string.Empty);
        }

        var manager = services.GetRequiredService<IToolbarManager>();
        var viewRenderer = services.GetRequiredService<IViewRenderer>();
        var toolbar = AsyncHelper.RunSync(() => manager.GetToolbarAsync(name));

        var builder = new StringBuilder();
        foreach (var item in toolbar.Items)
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
