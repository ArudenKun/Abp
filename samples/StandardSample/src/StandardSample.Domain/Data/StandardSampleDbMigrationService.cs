using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace StandardSample.Data;

public class StandardSampleDbMigrationService : ITransientDependency
{
    public ILogger<StandardSampleDbMigrationService> Logger { get; set; }

    private readonly IDataSeeder _dataSeeder;
    private readonly IEnumerable<IStandardSampleDbSchemaMigrator> _dbSchemaMigrators;

    public StandardSampleDbMigrationService(
        IDataSeeder dataSeeder,
        IEnumerable<IStandardSampleDbSchemaMigrator> dbSchemaMigrators
    )
    {
        _dataSeeder = dataSeeder;
        _dbSchemaMigrators = dbSchemaMigrators;
        Logger = NullLogger<StandardSampleDbMigrationService>.Instance;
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
