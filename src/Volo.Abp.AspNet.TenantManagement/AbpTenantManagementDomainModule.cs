using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Caching;
using Volo.Abp.Data;
using Volo.Abp.Domain;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectExtending.Modularity;
using Volo.Abp.Threading;

namespace Volo.Abp.TenantManagement;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpDddDomainModule),
    typeof(AbpCachingModule),
    typeof(AbpMultiTenancyModule),
    typeof(AbpObjectExtendingModule),
    typeof(AbpTenantManagementDomainSharedModule)
)]
public class AbpTenantManagementDomainModule : AbpModule
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(
            ServiceDescriptor.Transient<ITenantStore, TenantStore>()
        );
        context.Services.Replace(
            ServiceDescriptor.Transient<IConnectionStringResolver, MultiTenantConnectionStringResolver>()
        );
        context.Services.AddMapperlyObjectMapper<AbpTenantManagementDomainModule>();
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        OneTimeRunner.Run(() =>
        {
            ModuleExtensionConfigurationHelper.ApplyEntityConfigurationToEntity(
                TenantManagementModuleExtensionConsts.ModuleName,
                "Tenant",
                typeof(Tenant)
            );
        });
    }
}
