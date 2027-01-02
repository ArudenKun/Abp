using Volo.Abp.AspNet;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace Volo.Abp.BackgroundJobs;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpEntityFrameworkModule),
    typeof(AbpBackgroundJobsModule)
)]
public class AbpAspNetBackgroundJobsModule : AbpModule
{
}
