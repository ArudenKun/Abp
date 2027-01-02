using System.Threading.Tasks;

namespace StandardSample.Data;

public interface IStandardSampleDbSchemaMigrator
{
    Task MigrateAsync();
}
