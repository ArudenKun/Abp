using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.BlobStoring.Database;

public class EfDatabaseBlobContainerRepository<TDbContext> :
    EfRepository<TDbContext, DatabaseBlobContainer, Guid>,
    IDatabaseBlobContainerRepository
    where TDbContext : DbContext
{
    public EfDatabaseBlobContainerRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<DatabaseBlobContainer?> FindAsync(
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            container => container.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }
}
