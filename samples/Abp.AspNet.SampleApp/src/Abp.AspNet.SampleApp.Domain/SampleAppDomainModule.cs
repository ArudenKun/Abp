using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(SampleAppDomainSharedModule)
)]
public class SampleAppDomainModule : AbpModule
{
}
