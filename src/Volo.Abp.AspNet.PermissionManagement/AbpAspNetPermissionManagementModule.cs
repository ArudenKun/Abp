using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement.Identity;

namespace Volo.Abp.PermissionManagement;

[DependsOn(
    typeof(AbpPermissionManagementDomainModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpAspNetIdentityModule)
)]
public class AbpAspNetPermissionManagementModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Static permission definitions are defined in code and persisted as grants only.
        // The net48 EF6 integration does not store dynamic permission definitions, so use the
        // official no-op dynamic definition store instead of the DB-backed one.
        context.Services.Replace(
            ServiceDescriptor.Singleton<IDynamicPermissionDefinitionStore, NullDynamicPermissionDefinitionStore>()
        );

        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });
    }
}
