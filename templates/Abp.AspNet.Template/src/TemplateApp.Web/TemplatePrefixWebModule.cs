using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TemplateApp.Menus;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Mvc.UI.Theming;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Identity.Owin;
using Volo.Abp.Modularity;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Ui.Branding;

namespace TemplateApp;

[DependsOn(
    typeof(AbpAspNetMvcModule),
    typeof(AbpAspNetIdentityOwinModule),
    typeof(TemplatePrefixHttpApiModule),
    typeof(TemplatePrefixEntityFrameworkModule),
    typeof(TemplatePrefixApplicationModule),
    typeof(TemplatePrefixDomainModule),
    typeof(TemplatePrefixDomainSharedModule),
    typeof(TemplatePrefixApplicationContractsModule)
)]
public class TemplatePrefixWebModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Singleton<IBrandingProvider, TemplatePrefixBrandingProvider>()
        );

        Configure<AbpRateLimitingOptions>(options =>
        {
            options.IsEnabled = true;
            options.PermitLimit = 300;
            options.Window = TimeSpan.FromMinutes(1);
            options.Rules.Add(new AbpRateLimitingRule
            {
                Name = "auth",
                PathPrefix = "/Account/",
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(5),
                OnlyUnsafeMethods = true
            });
            options.IgnoredPaths.Add("/hangfire");
        });
        Configure<AbpAspNetOwinOptions>(options =>
        {
            options.EnableRequestLocalization = false;
        });

        Configure<AbpAspNetMvcOptions>(options =>
        {
            options.ApplicationName = "TemplatePrefix";
        });

        Configure<AbpErrorPageOptions>(options =>
        {
            options.ErrorViewUrls["404"] = "~/Views/Shared/NotFound.cshtml";
            options.ErrorViewUrls["500"] = "~/Views/Shared/Error.cshtml";
        });

        Configure<AbpThemingOptions>(options =>
        {
            options.DefaultThemeName = "TemplateUiTheme";
            options.AddTheme(new BasicTheme());
            options.AddTheme(new AdminLteTheme());
        });

        Configure<AbpToolbarOptions>(options =>
        {
            options.Contributors.Add(new TemplatePrefixToolbarContributor());
        });

        Configure<AbpBundlingOptions>(options =>
        {
            options.ScriptBundles.Add(StandardBundles.Scripts.Global, bundle =>
            {
                bundle.AddContributors(new ExistingFilesBundleContributor(
                    "~/Content/libs/jquery/jquery.min.js",

                    "~/Content/libs/lodash/lodash.min.js",
                    "~/Content/libs/bootstrap/bootstrap.bundle.min.js",
                    "~/Content/libs/admin-lte/js/adminlte.min.js",
                    "~/Content/libs/moment/moment.min.js",
                    "~/Content/libs/luxon/luxon.min.js",
                    "~/Content/libs/select2/js/select2.min.js",
                    "~/Content/abp/bootstrap-datepicker/bootstrap-datepicker.js",
                    "~/Content/abp/bootstrap-daterangepicker/daterangepicker.js",
                    "~/Content/libs/datatables/dataTables.min.js",
                    "~/Content/libs/datatables/dataTables.bootstrap5.min.js",
                    "~/Content/libs/datatables/dataTables.responsive.min.js",
                    "~/Content/libs/datatables/responsive.bootstrap5.min.js",
                    "~/Content/libs/jquery/jquery.validate.min.js",
                    "~/Content/abp/jquery-validation/abp.jquery.validate.js",
                    "~/Content/abp/jquery-validation-unobtrusive/jquery.validate.unobtrusive.js",
                    "~/Content/libs/sweetalert2/sweetalert2.all.min.js",
                    "~/Content/abp/core/abp.js",
                    "~/Content/abp/jquery/abp.jquery.js",
                    "~/Content/abp/mvc5/abp.mvc5.js",
                    "~/Content/abp/theme-shared/jquery-extensions.js",
                    "~/Content/abp/theme-shared/jquery-form-extensions.js",
                    "~/Content/abp/luxon/abp.luxon.js",
                    "~/Content/abp/mvc5/abp.ajax.js",
                    "~/Content/abp/mvc5/abp.validation.js",
                    "~/Content/libs/timeago/timeago.full.min.js",
                    "~/Content/abp/timeago/abp.timeago.js",
                    "~/Content/abp/theme-shared/abp-sweetalert2.js",
                    "~/Content/abp/theme-shared/abp-toast.js",
                    "~/Content/abp/theme-shared/dom-event-handlers.js",
                    "~/Content/abp/theme-shared/datatables-extensions.js",
                    "~/Content/abp/theme-shared/ui-extensions.js",
                    "~/Content/abp/theme-shared/modal-manager.js",
                    "~/Content/abp/theme-shared/date-range-picker-extensions.js",
                    "~/Content/abp/theme-shared/widget-manager.js",
                    "~/Content/abp/themes/basic/layout.js",
                    "~/Content/abp/themes/adminlte/layout.js"
                ));
            });

            options.StyleBundles.Add(StandardBundles.Styles.Global, bundle =>
            {
                bundle.AddContributors(new ExistingFilesBundleContributor(
                    "~/Content/libs/bootstrap/bootstrap.min.css",
                    "~/Content/libs/admin-lte/css/adminlte.min.css",
                    "~/Content/libs/datatables/dataTables.bootstrap5.min.css",
                    "~/Content/libs/datatables/responsive.bootstrap5.min.css",
                    "~/Content/abp/theme-shared/datatables-styles.css",
                    "~/Content/abp/theme-shared/date-range-picker-styles.css",
                    "~/Content/css/datatables-extensions.css",
                    "~/Content/abp/core/abp.css",
                    "~/Content/abp/theme-shared/abp-toast.css",
                    "~/Content/libs/sweetalert2/sweetalert2.min.css",
                    "~/Content/libs/select2/css/select2.min.css",
                    "~/Content/libs/select2/css/select2-bootstrap-5-theme.min.css",
                    "~/Content/libs/bootstrap-datepicker/bootstrap-datepicker3.min.css",
                    "~/Content/abp/bootstrap-daterangepicker/daterangepicker.css",
                    "~/Content/abp/themes/basic/googlefonts.css",
                    "~/Content/abp/themes/basic/layout.css",
                    "~/Content/abp/themes/adminlte/googlefonts.css",
                    "~/Content/abp/themes/adminlte/layout.css"
                ));
            });

            options.StyleBundles.Add("AccountStyles", bundle =>
            {
                bundle.AddContributors(new ExistingFilesBundleContributor(
                    "~/Content/libs/bootstrap/bootstrap.min.css",
                    "~/Content/libs/admin-lte/css/adminlte.min.css",
                    "~/Content/abp/core/abp.css",
                    "~/Content/abp/theme-shared/abp-toast.css",
                    "~/Content/abp/theme-shared/date-range-picker-styles.css",
                    "~/Content/libs/sweetalert2/sweetalert2.min.css",
                    "~/Content/abp/themes/basic/googlefonts.css",
                    "~/Content/abp/themes/basic/layout.css",
                    "~/Content/abp/themes/adminlte/googlefonts.css",
                    "~/Content/abp/themes/adminlte/layout.css"
                ));
            });

            options.StyleBundles.Add("EmptyStyles", bundle =>
            {
                bundle.AddContributors(new ExistingFilesBundleContributor(
                    "~/Content/libs/bootstrap/bootstrap.min.css",
                    "~/Content/libs/admin-lte/css/adminlte.min.css",
                    "~/Content/abp/themes/basic/googlefonts.css",
                    "~/Content/abp/themes/basic/layout.css",
                    "~/Content/abp/themes/adminlte/googlefonts.css",
                    "~/Content/abp/themes/adminlte/layout.css"
                ));
            });
        });

        Configure<AbpNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new TemplatePrefixMenuContributor());
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var logger = context.ServiceProvider.GetRequiredService<ILogger<TemplatePrefixWebModule>>();
        logger.LogInformation(
            "TemplatePrefix web module initialized. Environment: {Environment}, BaseDirectory: {BaseDirectory}",
            System.Web.Hosting.HostingEnvironment.IsHosted ? "SystemWeb" : "SelfHost",
            AppDomain.CurrentDomain.BaseDirectory
        );
    }
}