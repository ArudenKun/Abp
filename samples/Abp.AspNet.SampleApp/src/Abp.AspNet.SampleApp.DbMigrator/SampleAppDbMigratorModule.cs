using Abp.AspNet.SampleApp.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace Abp.AspNet.SampleApp.DbMigrator;

[DependsOn(
    typeof(SampleAppEntityFrameworkModule),
    typeof(SampleAppApplicationModule),
    typeof(SampleAppApplicationContractsModule)
)]
public class SampleAppDbMigratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<
            IAbpDbMigrator,
            AbpDbMigrator<SampleDbContext, Configuration>
        >();
    }
}
