using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Mvc.ApplicationConfigurations;
using Volo.Abp.AspNet.Mvc.ApplicationConfigurations.ObjectExtending;
using Volo.Abp.AspNet.Mvc.Auditing;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.DependencyInjection;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Features;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.Security.AntiForgery;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.AspNet.Mvc.UI.Alerts;
using Volo.Abp.AspNet.Mvc.UI.LayoutHooks;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Mvc.UI.Theming;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Volo.Abp.AspNet.Mvc.UI.Widgets;
using Volo.Abp.AspNet.Mvc.VirtualFileSystem;
using Volo.Abp.Ui.Branding;
using Volo.Abp.AspNet.Mvc.Uow;
using Volo.Abp.AspNet.Mvc.Validation;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Owin.Web;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.SimpleStateChecking;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc;

/// <summary>
/// ASP.NET MVC 5 integration module for ABP on ASP.NET (.NET Framework 4.8).
/// Registers controllers in DI, a DI backed controller factory, and global authorization, auditing,
/// validation, unit of work and exception handling filters.
/// </summary>
[DependsOn(
    typeof(AbpAspNetOwinModule),
    typeof(AbpAspNetBundlingModule),
    typeof(AbpSettingsModule),
    typeof(AbpFeaturesModule),
    typeof(AbpUiNavigationModule),
    typeof(AbpVirtualFileSystemModule)
)]
public class AbpAspNetMvcModule : AbpModule
{
    private AbpMvcStaticRegistration? _staticRegistration;

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddConventionalRegistrar(new AbpMvcConventionalRegistrar());
        context.Services.OnRegistered(registration =>
        {
            if (registration.ImplementationType != null &&
                typeof(System.Web.Mvc.Controller).IsAssignableFrom(registration.ImplementationType))
            {
                registration.Interceptors.Remove<FeatureInterceptor>();
                registration.Interceptors.Remove<GlobalFeatureInterceptor>();
            }
        });
        AutoAddWidgets(context.Services);
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddSingleton<AbpMvcServiceProviderAccessor>();
        services.TryAddSingleton<AbpMvcControllerFactory>();

        services.TryAddSingleton<AbpMvcAuthorizeFilter>();
        services.TryAddSingleton<AbpMvcFeatureFilter>();
        services.TryAddSingleton<AbpMvcGlobalFeatureFilter>();
        services.TryAddSingleton<AbpMvcAuditFilter>();
        services.TryAddSingleton<AbpMvcValidationFilter>();
        services.TryAddSingleton<AbpMvcUowFilter>();
        services.TryAddSingleton<AbpMvcExceptionFilter>();
        services.TryAddSingleton<AbpMvcErrorPageFilter>();
        services.TryAddSingleton<AbpMvcAntiForgeryFilter>();
        services.TryAddSingleton<IAbpWebErrorHandler, AbpMvcWebErrorHandler>();

        services.TryAddTransient<AbpMvcErrorResultFactory>();
        services.TryAddSingleton<AbpMvcErrorPageResultFactory>();
        services.TryAddScoped<IAlertManager, AlertManager>();
        services.TryAddTransient<IViewRenderer, MvcViewRenderer>();
        services.TryAddSingleton<IThemeSelector, DefaultThemeSelector>();
        services.TryAddScoped<IThemeManager, ThemeManager>();
        services.TryAddSingleton<IBrandingProvider, DefaultBrandingProvider>();
        services.TryAddScoped<IPageLayout, PageLayout>();
        services.TryAddTransient(typeof(ISimpleStateCheckerManager<>), typeof(SimpleStateCheckerManager<>));
        services.TryAddTransient<IToolbarManager, ToolbarManager>();
        services.TryAddTransient<ILayoutHookManager, LayoutHookManager>();
        services.TryAddScoped<IPageWidgetManager, PageWidgetManager>();
        services.TryAddTransient<IWidgetManager, WidgetManager>();
        services.TryAddSingleton<AbpVirtualFileAssetResolver>();
        services.TryAddTransient<AbpVirtualFilesMiddleware>();
        services.TryAddTransient<AbpGlobalAssetsBuilder>();
        services.Replace(
            ServiceDescriptor.Singleton<IAbpWebRootFileProvider>(provider =>
                new AbpVirtualFileSystemWebRootFileProvider(
                    provider.GetRequiredService<IVirtualFileProvider>(),
                    provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AbpWebRootOptions>>().Value,
                    provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AbpMvcVirtualFileSystemOptions>>().Value
                )
            )
        );
        services.TryAddTransient<IAbpMvcModelStateValidator, AbpMvcModelStateValidator>();
        services.TryAddTransient<AbpApplicationConfigurationScriptBuilder>();
        services.TryAddTransient<AbpApplicationLocalizationScriptBuilder>();
        services.TryAddEnumerable(
            ServiceDescriptor.Transient<IMenuItemUrlProvider, AbpCultureMenuItemUrlProvider>()
        );
        services.TryAddSingleton<IExtensionPropertyAttributeDtoFactory, ExtensionPropertyAttributeDtoFactory>();
        services.TryAddSingleton<ICachedObjectExtensionsDtoService, CachedObjectExtensionsDtoService>();
        services.TryAddTransient<IMultiTenantUrlProvider, MultiTenantUrlProvider>();
        services.TryAddTransient<IAppUrlProvider, AppUrlProvider>();

        context.Services
            .AddOptions<AppUrlOptions>()
            .Configure<IConfiguration>((options, configuration) =>
            {
                var selfUrl = configuration["App:SelfUrl"];
                if (!string.IsNullOrWhiteSpace(selfUrl))
                {
                    options.Applications["MVC"].RootUrl = selfUrl;
                }

                var allowedUrls = configuration["App:RedirectAllowedUrls"];
                if (!string.IsNullOrWhiteSpace(allowedUrls))
                {
                    foreach (var url in allowedUrls!.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var value = url.Trim();
                        if (value.Length > 0 && !options.RedirectAllowedUrls.Contains(value))
                        {
                            options.RedirectAllowedUrls.Add(value);
                        }
                    }
                }
            });
    }

    private static void AutoAddWidgets(IServiceCollection services)
    {
        var widgetTypes = new System.Collections.Generic.List<System.Type>();

        services.OnRegistered(context =>
        {
            if (context.ImplementationType != null &&
                WidgetAttribute.IsWidget(context.ImplementationType))
            {
                widgetTypes.Add(context.ImplementationType);
            }
        });

        services.Configure<AbpWidgetOptions>(options =>
        {
            foreach (var widgetType in widgetTypes)
            {
                if (options.Widgets.Find(widgetType) == null)
                {
                    options.Widgets.Add(new WidgetDefinition(widgetType));
                }
            }
        });
    }

    public override void OnPostApplicationInitialization(ApplicationInitializationContext context)
    {
        var globalAssetsBuilder = context.ServiceProvider.GetService<AbpGlobalAssetsBuilder>();
        if (globalAssetsBuilder != null)
        {
            Volo.Abp.Threading.AsyncHelper.RunSync(() => globalAssetsBuilder.BuildAsync());
        }

        AbpMvcVirtualFileSystemRegistrar.Register(context.ServiceProvider);
        _staticRegistration = AbpMvcStaticRegistration.Register(context.ServiceProvider);
    }

    public override void OnApplicationShutdown(ApplicationShutdownContext context)
    {
        _staticRegistration?.Dispose();
        _staticRegistration = null;
    }
}
