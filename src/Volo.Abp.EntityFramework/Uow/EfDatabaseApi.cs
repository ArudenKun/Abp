using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace Volo.Abp.EntityFramework.Uow;

public class EfDatabaseApi<TDbContext> : IDatabaseApi, ISupportsSavingChanges
    where TDbContext : DbContext
{
    public TDbContext DbContext { get; }

    public EfDatabaseApi(TDbContext dbContext)
    {
        DbContext = Check.NotNull(dbContext, nameof(dbContext));
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return DbContext.SaveChangesAsync(cancellationToken);
    }
}

public class EfTransactionApi : ITransactionApi, ISupportsRollback
{
    public DbContextTransaction DbContextTransaction { get; }

    public EfTransactionApi(DbContextTransaction dbContextTransaction)
    {
        DbContextTransaction = Check.NotNull(dbContextTransaction, nameof(dbContextTransaction));
    }

    public Task CommitAsync(CancellationToken cancellationToken = default)
    {
        DbContextTransaction.Commit();
        return Task.CompletedTask;
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        DbContextTransaction.Rollback();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        DbContextTransaction.Dispose();
    }
}
