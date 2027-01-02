using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace StandardSample.Data;

public class NullStandardSampleDbSchemaMigrator : IStandardSampleDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
