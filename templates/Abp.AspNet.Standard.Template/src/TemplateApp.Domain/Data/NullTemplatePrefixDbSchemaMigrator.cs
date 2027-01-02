using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace TemplateApp.Data;

public class NullTemplatePrefixDbSchemaMigrator : ITemplatePrefixDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
