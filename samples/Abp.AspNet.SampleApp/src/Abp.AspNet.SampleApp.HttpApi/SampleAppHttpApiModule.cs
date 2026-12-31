using Volo.Abp.AspNet.WebApi;
using Volo.Abp.Identity;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpAspNetWebApiModule),
    typeof(SampleAppApplicationModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppHttpApiModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpAspNetWebApiOptions>(options =>
        {
            options.ConventionalControllers.Create(typeof(SampleAppApplicationModule).Assembly);
            options.ConventionalControllers.Create(typeof(IdentityUserAppService).Assembly);
            options.ConventionalControllers.Create(typeof(PermissionAppService).Assembly);
        });
    }
}
