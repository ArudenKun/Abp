using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Uow;

namespace Volo.Abp.EntityFramework6.Uow;

public class Ef6DatabaseApi<TDbContext> : IDatabaseApi, ISupportsSavingChanges
    where TDbContext : DbContext
{
    public TDbContext DbContext { get; }

    public Ef6DatabaseApi(TDbContext dbContext)
    {
        DbContext = Check.NotNull(dbContext, nameof(dbContext));
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return DbContext.SaveChangesAsync(cancellationToken);
    }
}

public class Ef6TransactionApi : ITransactionApi, ISupportsRollback
{
    public DbContextTransaction DbContextTransaction { get; }

    public Ef6TransactionApi(DbContextTransaction dbContextTransaction)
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
