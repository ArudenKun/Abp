using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Identity.Owin;
using Volo.Abp.Modularity;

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

        Configure<AbpAspNetOwinOptions>(options =>
        {
            options.EnableRequestLocalization = false;
        });

        Configure<AbpAspNetMvcOptions>(options =>
        {
            options.ApplicationName = "TemplatePrefix";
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