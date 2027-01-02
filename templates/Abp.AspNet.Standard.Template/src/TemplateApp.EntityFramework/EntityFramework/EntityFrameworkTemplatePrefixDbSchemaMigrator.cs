using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using TemplateApp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFramework;

namespace TemplateApp.EntityFramework;

public class EntityFrameworkTemplatePrefixDbSchemaMigrator :
    ITemplatePrefixDbSchemaMigrator,
    ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkTemplatePrefixDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Task MigrateAsync()
    {
        return _serviceProvider.GetRequiredService<IAbpDbMigrator>().MigrateAsync();
    }
}
