using Volo.Abp.Modularity;

namespace TemplateApp;

[DependsOn(typeof(TemplatePrefixDomainSharedModule))]
public class TemplatePrefixApplicationContractsModule : AbpModule
{
}
