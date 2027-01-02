using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using StandardSample.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;

namespace StandardSample.EntityFramework;

public class EntityFrameworkStandardSampleDbSchemaMigrator :
    IStandardSampleDbSchemaMigrator,
    ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkStandardSampleDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task MigrateAsync()
    {
        return _serviceProvider.GetRequiredService<IAbpDbMigrator>().MigrateAsync();
    }
}
