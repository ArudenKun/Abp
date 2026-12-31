using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace TemplateApp;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(TemplatePrefixDomainSharedModule)
)]
public class TemplatePrefixDomainModule : AbpModule
{
}
