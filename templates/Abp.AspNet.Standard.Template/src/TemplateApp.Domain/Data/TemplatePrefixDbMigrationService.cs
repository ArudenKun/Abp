using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace TemplateApp.Data;

public class TemplatePrefixDbMigrationService : ITransientDependency
{
    public ILogger<TemplatePrefixDbMigrationService> Logger { get; set; }

    private readonly IDataSeeder _dataSeeder;
    private readonly IEnumerable<ITemplatePrefixDbSchemaMigrator> _dbSchemaMigrators;

    public TemplatePrefixDbMigrationService(
        IDataSeeder dataSeeder,
        IEnumerable<ITemplatePrefixDbSchemaMigrator> dbSchemaMigrators
    )
    {
        _dataSeeder = dataSeeder;
        _dbSchemaMigrators = dbSchemaMigrators;
        Logger = NullLogger<TemplatePrefixDbMigrationService>.Instance;
    }

    public virtual async Task MigrateAsync()
    {
        Logger.LogInformation("Started database migrations...");

        foreach (var migrator in _dbSchemaMigrators)
        {
            await migrator.MigrateAsync();
        }

        await _dataSeeder.SeedAsync(new DataSeedContext());

        Logger.LogInformation("Successfully completed database migrations.");
    }
}
