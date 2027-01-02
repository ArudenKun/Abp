using System.Threading.Tasks;

namespace TemplateApp.Data;

public interface ITemplatePrefixDbSchemaMigrator
{
    Task MigrateAsync();
}
