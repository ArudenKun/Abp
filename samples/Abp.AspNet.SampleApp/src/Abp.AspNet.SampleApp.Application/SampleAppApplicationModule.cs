using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpDddApplicationModule),
    typeof(SampleAppDomainModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppApplicationModule : AbpModule
{
}
