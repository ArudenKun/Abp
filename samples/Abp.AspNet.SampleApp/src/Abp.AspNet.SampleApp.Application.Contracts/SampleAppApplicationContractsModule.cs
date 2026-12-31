using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Modularity;

namespace Abp.AspNet.SampleApp;

[DependsOn(typeof(SampleAppDomainSharedModule))]
public class SampleAppApplicationContractsModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IPermissionDefinitionProvider, SampleAppPermissionDefinitionProvider>();
    }
}
