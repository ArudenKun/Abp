using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity.EntityFramework;

public class EfPermissionDefinitionRecordRepository<TDbContext> :
    EfRepository<TDbContext, PermissionDefinitionRecord, Guid>,
    IPermissionDefinitionRecordRepository
    where TDbContext : DbContext
{
    public EfPermissionDefinitionRecordRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<PermissionDefinitionRecord?> FindByNameAsync(
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            record => record.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }
}
