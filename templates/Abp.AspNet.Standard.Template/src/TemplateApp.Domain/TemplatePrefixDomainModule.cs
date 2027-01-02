using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TemplateApp.MultiTenancy;
using Volo.Abp.AuditLogging;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.Caching;
using Volo.Abp.Domain;
using Volo.Abp.Emailing;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace TemplateApp;

[DependsOn(
    typeof(TemplatePrefixDomainSharedModule),
    typeof(AbpDddDomainModule),
    typeof(AbpCachingModule),
    typeof(AbpEmailingModule),
    typeof(AbpAspNetIdentityModule),
    typeof(AbpAspNetPermissionManagementModule),
    typeof(AbpAspNetSettingManagementModule),
    typeof(AbpAspNetAuditLoggingModule),
    typeof(AbpAspNetFeatureManagementModule),
    typeof(AbpAspNetBlobStoringDatabaseModule),
    typeof(AbpAspNetBackgroundJobsModule),
    typeof(AbpTenantManagementDomainModule)
)]
public class TemplatePrefixDomainModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpMultiTenancyOptions>(options =>
        {
            options.IsEnabled = MultiTenancyConsts.IsEnabled;
        });

#if DEBUG
        context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
#endif
    }
}
