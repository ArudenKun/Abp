using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Application;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;

namespace Volo.Abp.Identity;

[DependsOn(
    typeof(AbpAspNetIdentityModule),
    typeof(AbpIdentityApplicationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpMapperlyModule)
)]
public class AbpAspNetIdentityApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<IPermissionDefinitionProvider, IdentityPermissionDefinitionProvider>();
    }
}
