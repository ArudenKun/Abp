using Volo.Abp.AspNet;
using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Volo.Abp.SettingManagement;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpSettingManagementDomainModule),
    typeof(AbpDddApplicationModule)
)]
public class AbpAspNetSettingManagementModule : AbpModule
{
}
