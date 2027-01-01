using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.Caching;
using Volo.Abp.Domain;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;

namespace Volo.Abp.PermissionManagement;

[DependsOn(
    typeof(AbpPermissionManagementDomainSharedModule),
    typeof(AbpDddDomainModule),
    typeof(AbpAuthorizationModule),
    typeof(AbpCachingModule),
    typeof(AbpAspNetIdentityModule)
)]
public class AbpAspNetPermissionManagementModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.Replace(
            ServiceDescriptor.Transient<IPermissionStore, AbpPermissionStore>()
        );
        services.Replace(
            ServiceDescriptor.Transient<IResourcePermissionStore, ResourcePermissionStore>()
        );
        services.TryAddTransient<IResourcePermissionManager, ResourcePermissionManager>();

        Configure<PermissionManagementOptions>(options =>
        {
            options.ProviderPolicies[UserResourcePermissionValueProvider.ProviderName] =
                "AbpIdentity.Users.ManagePermissions";
            options.ProviderPolicies[RoleResourcePermissionValueProvider.ProviderName] =
                "AbpIdentity.Roles.ManagePermissions";

            options.ResourceManagementProviders.Add<UserResourcePermissionManagementProvider>();
            options.ResourceManagementProviders.Add<RoleResourcePermissionManagementProvider>();
            options.ResourcePermissionProviderKeyLookupServices.Add<UserResourcePermissionProviderKeyLookupService>();
            options.ResourcePermissionProviderKeyLookupServices.Add<RoleResourcePermissionProviderKeyLookupService>();
        });
    }
}
