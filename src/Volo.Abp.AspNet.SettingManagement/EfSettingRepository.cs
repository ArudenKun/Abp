using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.SettingManagement;

public class EfSettingRepository<TDbContext> : EfRepository<TDbContext, Setting, Guid>, ISettingRepository
    where TDbContext : DbContext
{
    public EfSettingRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Setting> FindAsync(
        string name,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return (await query.FirstOrDefaultAsync(
            setting =>
                setting.Name == name &&
                setting.ProviderName == providerName &&
                setting.ProviderKey == providerKey,
            GetCancellationToken(cancellationToken)
        ))!;
    }

    public virtual async Task<List<Setting>> GetListAsync(
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(setting =>
                setting.ProviderName == providerName &&
                setting.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<Setting>> GetListAsync(
        string[] names,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(setting =>
                names.Contains(setting.Name) &&
                setting.ProviderName == providerName &&
                setting.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
