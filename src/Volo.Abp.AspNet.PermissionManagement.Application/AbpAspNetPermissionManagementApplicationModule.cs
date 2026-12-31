using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Volo.Abp.PermissionManagement;

[DependsOn(
    typeof(AbpAspNetPermissionManagementModule),
    typeof(AbpPermissionManagementApplicationContractsModule),
    typeof(AbpDddApplicationModule)
)]
public class AbpAspNetPermissionManagementApplicationModule : AbpModule
{
}
