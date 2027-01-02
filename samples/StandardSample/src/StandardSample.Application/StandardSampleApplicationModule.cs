using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application;
using Volo.Abp.AuditLogging;
using Volo.Abp.Caching;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace StandardSample;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(AbpAspNetIdentityApplicationModule),
    typeof(AbpAspNetPermissionManagementApplicationModule),
    typeof(AbpAspNetSettingManagementModule),
    typeof(AbpAspNetAuditLoggingModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpCachingModule),
    typeof(AbpMapperlyModule),
    typeof(StandardSampleDomainModule),
    typeof(StandardSampleApplicationContractsModule)
)]
public class StandardSampleApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddDistributedMemoryCache();
    }
}
