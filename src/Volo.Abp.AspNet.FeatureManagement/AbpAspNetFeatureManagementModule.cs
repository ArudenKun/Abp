using Volo.Abp.AspNet;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace Volo.Abp.FeatureManagement;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpEntityFrameworkModule),
    typeof(AbpFeatureManagementDomainModule)
)]
public class AbpAspNetFeatureManagementModule : AbpModule
{
}
