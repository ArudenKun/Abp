using System.Data.Entity.Migrations;
using StandardSample.EntityFramework;

namespace StandardSample.Migrations;

public class Configuration : DbMigrationsConfiguration<StandardSampleDbContext>
{
    public Configuration()
    {
        AutomaticMigrationsEnabled = false;
        AutomaticMigrationDataLossAllowed = false;
        ContextKey = "StandardSample.EntityFramework6.StandardSampleDbContext";
    }

    protected override void Seed(StandardSampleDbContext context)
    {
        // Data seeding is handled by StandardSampleDataSeederContributor (IDataSeeder)
        // after migrations are applied by the DbMigrator console project.
    }
}
