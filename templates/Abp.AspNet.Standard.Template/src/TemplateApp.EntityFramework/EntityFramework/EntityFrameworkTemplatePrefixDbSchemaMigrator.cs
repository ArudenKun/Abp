using System.Threading.Tasks;
using TemplateApp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;

namespace TemplateApp.EntityFramework;

public class EntityFrameworkTemplatePrefixDbSchemaMigrator :
    ITemplatePrefixDbSchemaMigrator,
    ITransientDependency
{
    private readonly IAbpDbMigrator _migrator;

    public EntityFrameworkTemplatePrefixDbSchemaMigrator(IAbpDbMigrator migrator)
    {
        _migrator = migrator;
    }

    public Task MigrateAsync()
    {
        return _migrator.MigrateAsync();
    }
}
