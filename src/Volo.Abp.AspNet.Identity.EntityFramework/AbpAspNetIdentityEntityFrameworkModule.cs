using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace Volo.Abp.Identity.EntityFramework;

[DependsOn(
    typeof(AbpAspNetIdentityModule),
    typeof(AbpEntityFrameworkModule)
)]
public class AbpAspNetIdentityEntityFrameworkModule : AbpModule
{
}
