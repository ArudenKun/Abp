using Volo.Abp.AspNet.WebApi;
using Volo.Abp.Modularity;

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
        });
    }
}
