using StandardSample.EntityFramework;
using StandardSample.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace StandardSample.DbMigrator;

[DependsOn(
    typeof(StandardSampleEntityFrameworkModule),
    typeof(StandardSampleApplicationModule),
    typeof(StandardSampleApplicationContractsModule)
)]
public class StandardSampleDbMigratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<
            IAbpDbMigrator,
            AbpDbMigrator<StandardSampleDbContext, Configuration>
        >();
    }
}
