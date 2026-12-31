using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Migrations;
using System.Data.Entity.Migrations.Infrastructure;
using System.Threading;
using System.Threading.Tasks;

namespace Volo.Abp.EntityFramework;

public interface IAbpDbMigrator
{
    void Migrate();

    Task MigrateAsync(CancellationToken cancellationToken = default);

    string GenerateScript(string? fromMigration = "0", string? toMigration = null);

    Task<string> GenerateScriptAsync(
        string? fromMigration = "0",
        string? toMigration = null,
        CancellationToken cancellationToken = default
    );
}

public class AbpDbMigrator<TDbContext, TConfiguration> : IAbpDbMigrator
    where TDbContext : DbContext
    where TConfiguration : DbMigrationsConfiguration<TDbContext>, new()
{
    private readonly TDbContext _dbContext;

    public AbpDbMigrator(TDbContext dbContext)
    {
        _dbContext = Check.NotNull(dbContext, nameof(dbContext));
    }

    protected virtual string ProviderInvariantName => "System.Data.SqlClient";

    public virtual void Migrate()
    {
        var migrator = new DbMigrator(CreateConfiguration());
        migrator.Update();
    }

    public virtual Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Migrate();
        return Task.CompletedTask;
    }

    public virtual string GenerateScript(string? fromMigration = "0", string? toMigration = null)
    {
        var migrator = new DbMigrator(CreateConfiguration());
        var scriptingMigrator = new MigratorScriptingDecorator(migrator);
        return scriptingMigrator.ScriptUpdate(
            fromMigration ?? DbMigrator.InitialDatabase,
            toMigration!
        );
    }

    public virtual Task<string> GenerateScriptAsync(
        string? fromMigration = "0",
        string? toMigration = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GenerateScript(fromMigration, toMigration));
    }

    protected virtual TConfiguration CreateConfiguration()
    {
        return new TConfiguration
        {
            TargetDatabase = new DbConnectionInfo(
                _dbContext.Database.Connection.ConnectionString,
                ProviderInvariantName
            )
        };
    }
}
