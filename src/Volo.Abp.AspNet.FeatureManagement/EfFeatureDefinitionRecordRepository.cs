using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.FeatureManagement;

public class EfFeatureDefinitionRecordRepository<TDbContext> :
    EfRepository<TDbContext, FeatureDefinitionRecord, Guid>,
    IFeatureDefinitionRecordRepository
    where TDbContext : DbContext
{
    public EfFeatureDefinitionRecordRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<FeatureDefinitionRecord?> FindByNameAsync(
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
