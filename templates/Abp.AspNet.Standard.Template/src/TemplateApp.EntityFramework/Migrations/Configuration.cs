using System.Data.Entity.Migrations;
using TemplateApp.EntityFramework;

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
        // Data seeding is handled by TemplatePrefixDataSeederContributor (IDataSeeder)
        // after migrations are applied by the DbMigrator console project.
    }
}
