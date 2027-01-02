using Volo.Abp.Modularity;

namespace Abp.AspNet.SampleApp;

[DependsOn(typeof(SampleAppDomainSharedModule))]
public class SampleAppApplicationContractsModule : AbpModule
{
}
