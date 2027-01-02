using System.Threading.Tasks;
using StandardSample.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;

namespace StandardSample.EntityFramework;

public class EntityFrameworkStandardSampleDbSchemaMigrator :
    IStandardSampleDbSchemaMigrator,
    ITransientDependency
{
    private readonly IAbpDbMigrator _migrator;

    public EntityFrameworkStandardSampleDbSchemaMigrator(IAbpDbMigrator migrator)
    {
        _migrator = migrator;
    }

    public Task MigrateAsync()
    {
        return _migrator.MigrateAsync();
    }
}
