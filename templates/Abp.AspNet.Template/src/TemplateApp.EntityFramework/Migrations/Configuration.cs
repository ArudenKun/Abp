using System.Data.Entity.Migrations;

namespace TemplateApp.Migrations;

public class Configuration : DbMigrationsConfiguration<TemplatePrefixDbContext>
{
    public Configuration()
    {
        AutomaticMigrationsEnabled = false;
        AutomaticMigrationDataLossAllowed = false;
        ContextKey = "TemplateApp.EntityFramework6.TemplatePrefixDbContext";
    }

    protected override void Seed(TemplatePrefixDbContext context)
    {
        // Data seeding is handled by TemplatePrefixDataSeedContributor (IDataSeeder)
        // after migrations are applied by the DbMigrator console project.
    }
}
