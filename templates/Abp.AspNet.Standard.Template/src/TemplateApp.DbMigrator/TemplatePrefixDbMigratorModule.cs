using TemplateApp.EntityFramework;
using TemplateApp.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace TemplateApp.DbMigrator;

[DependsOn(
    typeof(TemplatePrefixEntityFrameworkModule),
    typeof(TemplatePrefixApplicationModule),
    typeof(TemplatePrefixApplicationContractsModule)
)]
public class TemplatePrefixDbMigratorModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddTransient<
            IAbpDbMigrator,
            AbpDbMigrator<TemplatePrefixDbContext, Configuration>
        >();
    }
}
