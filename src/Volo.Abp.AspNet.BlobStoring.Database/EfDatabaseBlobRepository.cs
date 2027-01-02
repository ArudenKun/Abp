using System;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.BlobStoring.Database;

public class EfDatabaseBlobRepository<TDbContext> :
    EfRepository<TDbContext, DatabaseBlob, Guid>,
    IDatabaseBlobRepository
    where TDbContext : DbContext
{
    public EfDatabaseBlobRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<DatabaseBlob?> FindAsync(
        Guid containerId,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            blob => blob.ContainerId == containerId && blob.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<bool> ExistsAsync(
        Guid containerId,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.AnyAsync(
            blob => blob.ContainerId == containerId && blob.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<bool> DeleteAsync(
        Guid containerId,
        string name,
        bool autoSave = false,
        CancellationToken cancellationToken = default
    )
    {
        var blob = await FindAsync(containerId, name, cancellationToken);
        if (blob == null)
        {
            return false;
        }

        await DeleteAsync(blob, autoSave, cancellationToken);
        return true;
    }
}
