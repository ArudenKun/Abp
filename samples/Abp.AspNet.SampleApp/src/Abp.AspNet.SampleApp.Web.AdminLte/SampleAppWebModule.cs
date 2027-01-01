using System;
using System.IO;
using Abp.AspNet.SampleApp.Jobs;
using Abp.AspNet.SampleApp.Menus;
using Hangfire;
using Hangfire.SqlServer;
using MailKit.Security;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Mvc.UI.Theming;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.AspNet.RealTime;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.Data;
using Volo.Abp.Identity.Owin;
using Volo.Abp.MailKit;
using Volo.Abp.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Settings;
using Volo.Abp.Threading;
using Volo.Abp.UI.Navigation;
using Volo.Abp.Ui.Branding;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpAspNetMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAspNetSignalRModule),
    typeof(AbpAspNetIdentityOwinModule),
    typeof(AbpHangfireModule),
    typeof(AbpBackgroundJobsHangfireModule),
    typeof(AbpBackgroundWorkersHangfireModule),
    typeof(AbpAspNetRealTimeModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(AbpMailKitModule),
    typeof(SampleAppHttpApiModule),
    typeof(SampleAppEntityFrameworkModule),
    typeof(SampleAppApplicationModule),
    typeof(SampleAppDomainModule),
    typeof(SampleAppDomainSharedModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppWebModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Singleton<IBrandingProvider, SampleAppBrandingProvider>()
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
        context.Services.AddAbpHangfire((serviceProvider, config) =>
        {
            var connectionStringResolver =
                serviceProvider.GetRequiredService<IConnectionStringResolver>();

            var connectionString = AsyncHelper.RunSync(() =>
                connectionStringResolver.ResolveAsync("Hangfire")
            );

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = AsyncHelper.RunSync(() =>
                    connectionStringResolver.ResolveAsync()
                );
            }

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new AbpException(
                    "Could not resolve a connection string for Hangfire. Configure ConnectionStrings:Hangfire or ConnectionStrings:Default."
                );
            }
            
            config.UseSqlServerStorage(
                connectionString,
                new SqlServerStorageOptions
                {
                    PrepareSchemaIfNecessary = true,
                    QueuePollInterval = TimeSpan.FromSeconds(1),
                }
            );
        });

        Configure<AbpRequestLocalizationOptions>(options =>
        {
            options.UseRouteBasedCulture = true;
        });

        Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsDynamicClaimsEnabled = true;
        });

        Configure<AbpAspNetMvcOptions>(options =>
        {
            options.ApplicationName = "SampleApp";
        });

        Configure<AbpErrorPageOptions>(options =>
        {
            options.ErrorViewUrls["404"] = "~/Views/Shared/NotFound.cshtml";
            options.ErrorViewUrls["500"] = "~/Views/Shared/Error.cshtml";
        });

        Configure<AbpThemingOptions>(options =>
        {
            options.DefaultThemeName = AdminLteTheme.ThemeName;
            options.AddTheme(new AdminLteTheme());
        });

        Configure<AbpToolbarOptions>(options =>
        {
            options.Contributors.Add(new SampleAppToolbarContributor());
        });

        Configure<AbpBundlingOptions>(options =>
        {
            options.ScriptBundles.Add(StandardBundles.Scripts.Global, bundle =>
            {
                bundle.AddFiles(
                    "~/libs/jquery/jquery.min.js",

                    "~/libs/lodash/lodash.min.js",
                    "~/libs/bootstrap/bootstrap.bundle.min.js",
                    "~/libs/admin-lte/js/adminlte.min.js",
                    "~/libs/moment/moment.min.js",
                    "~/libs/luxon/luxon.min.js",
                    "~/libs/select2/js/select2.min.js",
                    "~/abp/bootstrap-datepicker/bootstrap-datepicker.js",
                    "~/abp/bootstrap-daterangepicker/daterangepicker.js",
                    "~/libs/datatables/dataTables.min.js",
                    "~/libs/datatables/dataTables.bootstrap5.min.js",
                    "~/libs/datatables/dataTables.responsive.min.js",
                    "~/libs/datatables/responsive.bootstrap5.min.js",
                    "~/libs/jquery/jquery.validate.min.js",
                    "~/abp/jquery-validation/abp.jquery.validate.js",
                    "~/abp/jquery-validation-unobtrusive/jquery.validate.unobtrusive.js",
                    "~/libs/sweetalert2/sweetalert2.all.min.js",
                    "~/abp/core/abp.js",
                    "~/abp/jquery/abp.jquery.js",
                    "~/abp/mvc5/abp.mvc5.js",
                    "~/abp/theme-shared/jquery-extensions.js",
                    "~/abp/theme-shared/jquery-form-extensions.js",
                    "~/abp/luxon/abp.luxon.js",
                    "~/abp/mvc5/abp.ajax.js",
                    "~/abp/mvc5/abp.validation.js",
                    "~/libs/timeago/timeago.full.min.js",
                    "~/abp/timeago/abp.timeago.js",
                    "~/abp/theme-shared/abp-sweetalert2.js",
                    "~/abp/theme-shared/abp-toast.js",
                    "~/abp/theme-shared/dom-event-handlers.js",
                    "~/abp/theme-shared/datatables-extensions.js",
                    "~/abp/theme-shared/ui-extensions.js",
                    "~/abp/theme-shared/modal-manager.js",
                    "~/abp/theme-shared/date-range-picker-extensions.js",
                    "~/abp/theme-shared/widget-manager.js",
                    "~/abp/themes/adminlte/layout.js"
                );
            });

            options.StyleBundles.Add(StandardBundles.Styles.Global, bundle =>
            {
                bundle.AddFiles(
                    "~/libs/bootstrap/bootstrap.min.css",
                    "~/libs/bootstrap-icons/font/bootstrap-icons.min.css",
                    "~/css/bootstrap-icons-compat.css",
                    "~/libs/admin-lte/css/adminlte.min.css",
                    "~/libs/datatables/dataTables.bootstrap5.min.css",
                    "~/libs/datatables/responsive.bootstrap5.min.css",
                    "~/abp/theme-shared/datatables-styles.css",
                    "~/abp/theme-shared/date-range-picker-styles.css",
                    "~/abp/theme-shared/datatables-extensions.css",
                    "~/abp/core/abp.css",
                    "~/abp/theme-shared/abp-toast.css",
                    "~/libs/sweetalert2/sweetalert2.min.css",
                    "~/libs/select2/css/select2.min.css",
                    "~/libs/select2/css/select2-bootstrap-5-theme.min.css",
                    "~/libs/bootstrap-datepicker/bootstrap-datepicker3.min.css",
                    "~/abp/bootstrap-daterangepicker/daterangepicker.css",
                    "~/abp/themes/adminlte/googlefonts.css",
                    "~/abp/themes/adminlte/layout.css"
                );
            });

            options.StyleBundles.Add("AccountStyles", bundle =>
            {
                bundle.AddFiles(
                    "~/libs/bootstrap/bootstrap.min.css",
                    "~/libs/bootstrap-icons/font/bootstrap-icons.min.css",
                    "~/css/bootstrap-icons-compat.css",
                    "~/libs/admin-lte/css/adminlte.min.css",
                    "~/abp/core/abp.css",
                    "~/abp/theme-shared/abp-toast.css",
                    "~/abp/theme-shared/date-range-picker-styles.css",
                    "~/libs/sweetalert2/sweetalert2.min.css",
                    "~/abp/themes/adminlte/googlefonts.css",
                    "~/abp/themes/adminlte/layout.css"
                );
            });

            options.StyleBundles.Add("EmptyStyles", bundle =>
            {
                bundle.AddFiles(
                    "~/libs/bootstrap/bootstrap.min.css",
                    "~/libs/bootstrap-icons/font/bootstrap-icons.min.css",
                    "~/libs/admin-lte/css/adminlte.min.css",
                    "~/abp/themes/adminlte/googlefonts.css",
                    "~/abp/themes/adminlte/layout.css"
                );
            });
        });

        Configure<AbpNavigationOptions>(options =>
        {
            options.MenuContributors.Add(new SampleAppMenuContributor());
        });

        Configure<AbpHangfireOptions>(options =>
        {
            options.DefaultQueuePrefix = "sampleapp";
            options.ServerOptions = new BackgroundJobServerOptions { Queues = new[] { "default" } };
        });

        Configure<AbpMailKitOptions>(options =>
        {
            // A null value falls back to the Abp.Mailing.Smtp.EnableSsl setting.
            // StartTlsWhenAvailable works with both TLS-capable and plain local SMTP servers.
            options.SecureSocketOption = SecureSocketOptions.StartTlsWhenAvailable;
        });

        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.ConfigureDefault(container =>
            {
                container.UseFileSystem(fileSystem =>
                {
                    fileSystem.BasePath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "App_Data",
                        "blobs"
                    );
                    fileSystem.AppendContainerNameToBasePath = true;
                });
            });
        });

        Configure<SampleBlobUploadOptions>(options =>
        {
            options.MaxFileSizeBytes = 64L * 1024 * 1024;
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var logger = context.ServiceProvider.GetRequiredService<ILogger<SampleAppWebModule>>();
        logger.LogInformation(
            "SampleApp web module initialized. Environment: {Environment}, BaseDirectory: {BaseDirectory}",
            System.Web.Hosting.HostingEnvironment.IsHosted ? "SystemWeb" : "SelfHost",
            AppDomain.CurrentDomain.BaseDirectory
        );

        AsyncHelper.RunSync(() => context.AddBackgroundWorkerAsync<BookStatisticsWorker>());
    }
}
