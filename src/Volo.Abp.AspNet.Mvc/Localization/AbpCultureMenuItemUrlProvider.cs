using System;
using System.Threading.Tasks;
using Microsoft.Owin;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Localization;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.DependencyInjection;
using Volo.Abp.UI.Navigation;

namespace Volo.Abp.AspNet.Mvc.Localization;

/// <summary>
/// Prepends the current route culture prefix to menu item URLs when route-based localization is enabled.
/// Mirrors modern ABP's <c>AbpCultureMenuItemUrlProvider</c>.
/// </summary>
public class AbpCultureMenuItemUrlProvider : IMenuItemUrlProvider, ITransientDependency
{
    protected IOwinContextAccessor OwinContextAccessor { get; }
    protected AbpAspNetLocalizationOptions LocalizationOptions { get; }
    protected Microsoft.AspNetCore.RequestLocalization.AbpRequestLocalizationOptions RequestLocalizationOptions { get; }

    public AbpCultureMenuItemUrlProvider(
        IOwinContextAccessor owinContextAccessor,
        IOptions<AbpAspNetLocalizationOptions> localizationOptions,
        IOptions<Microsoft.AspNetCore.RequestLocalization.AbpRequestLocalizationOptions> requestLocalizationOptions)
    {
        OwinContextAccessor = Check.NotNull(owinContextAccessor, nameof(owinContextAccessor));
        LocalizationOptions = Check.NotNull(localizationOptions, nameof(localizationOptions)).Value;
        RequestLocalizationOptions = Check.NotNull(
            requestLocalizationOptions,
            nameof(requestLocalizationOptions)
        ).Value;
    }

    public virtual Task HandleAsync(MenuItemUrlProviderContext context)
    {
        Check.NotNull(context, nameof(context));

        if (!LocalizationOptions.UseRouteBasedCulture &&
            !RequestLocalizationOptions.UseRouteBasedCulture)
        {
            return Task.CompletedTask;
        }

        var culture = GetCurrentRouteCulture();
        if (string.IsNullOrWhiteSpace(culture) || context.Menu == null)
        {
            return Task.CompletedTask;
        }

        PrefixItems(context.Menu.Items, culture!);
        return Task.CompletedTask;
    }

    protected virtual string? GetCurrentRouteCulture()
    {
        var owinContext = OwinContextAccessor.Context;
        var path = owinContext?.Request?.Path.Value;
        if (!string.IsNullOrWhiteSpace(path))
        {
            var services = owinContext?.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
            var fromPath = AbpCultureUrlHelper.TryGetCultureFromPath(path, services);
            if (!string.IsNullOrWhiteSpace(fromPath))
            {
                return fromPath;
            }
        }

        try
        {
            var routeValues = System.Web.HttpContext.Current?
                .Request?
                .RequestContext?
                .RouteData?
                .Values;
            if (routeValues != null &&
                routeValues["culture"] is string routeCulture &&
                !string.IsNullOrWhiteSpace(routeCulture))
            {
                return routeCulture;
            }
        }
        catch
        {
            // HttpContext.Current may be unavailable in non-hosted tests.
        }

        return null;
    }

    protected virtual void PrefixItems(
        System.Collections.Generic.IEnumerable<ApplicationMenuItem> menuItems,
        string culture)
    {
        if (menuItems == null)
        {
            return;
        }

        foreach (var item in menuItems)
        {
            if (!string.IsNullOrWhiteSpace(item.Url))
            {
                item.Url = AbpCultureUrlHelper.PrefixUrl(item.Url, culture);
            }

            if (item.Items != null && item.Items.Count > 0)
            {
                PrefixItems(item.Items, culture);
            }
        }
    }
}
