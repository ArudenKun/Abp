using System.Data.Entity.Migrations;

namespace Abp.AspNet.SampleApp.Migrations;

public class Configuration : DbMigrationsConfiguration<SampleDbContext>
{
    public Configuration()
    {
        AutomaticMigrationsEnabled = false;
        AutomaticMigrationDataLossAllowed = false;
        ContextKey = "Abp.AspNet.SampleApp.EntityFramework6.SampleDbContext";
    }

    protected override void Seed(SampleDbContext context)
    {
        // Data seeding is handled by SampleAppDataSeedContributor (IDataSeeder)
        // after migrations are applied by the DbMigrator console project.
    }
}
