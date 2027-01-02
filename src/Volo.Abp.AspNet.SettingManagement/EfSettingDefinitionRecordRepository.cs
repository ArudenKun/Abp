using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.SettingManagement;

public class EfSettingDefinitionRecordRepository<TDbContext> :
    EfRepository<TDbContext, SettingDefinitionRecord, Guid>,
    ISettingDefinitionRecordRepository
    where TDbContext : DbContext
{
    public EfSettingDefinitionRecordRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<SettingDefinitionRecord?> FindByNameAsync(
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
