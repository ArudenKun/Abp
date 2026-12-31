using TemplateApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace TemplateApp;

[DependsOn(typeof(TemplatePrefixDomainSharedModule))]
public class TemplatePrefixApplicationContractsModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IPermissionDefinitionProvider, TemplatePrefixPermissionDefinitionProvider>();
    }
}
