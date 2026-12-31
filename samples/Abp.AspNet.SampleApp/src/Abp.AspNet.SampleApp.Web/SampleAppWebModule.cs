using System;
using System.IO;
using Abp.AspNet.SampleApp.Jobs;
using Hangfire;
using Hangfire.SqlServer;
using MailKit.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.BackgroundWorkers.Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.AspNet.RealTime;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.Data;
using Volo.Abp.Identity.Owin;
using Volo.Abp.MailKit;
using Volo.Abp.Modularity;
using Volo.Abp.Settings;
using Volo.Abp.Threading;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpAspNetMvcModule),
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
        Configure<AbpAspNetSecurityOptions>(options =>
        {
            if (!AbpAspNetHostEnvironment.IsDevelopment())
            {
                options.EnableHttpsRedirection = true;
                options.EnableHsts = true;
            }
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

        Configure<AbpAspNetOwinOptions>(options =>
        {
            options.EnableRequestLocalization = false;
        });

        Configure<AbpAspNetMvcOptions>(options =>
        {
            options.ApplicationName = "SampleApp";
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
