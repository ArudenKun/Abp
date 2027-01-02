using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.FeatureManagement;

public class EfFeatureValueRepository<TDbContext> :
    EfRepository<TDbContext, FeatureValue, Guid>,
    IFeatureValueRepository
    where TDbContext : DbContext
{
    public EfFeatureValueRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<FeatureValue?> FindAsync(
        string name,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            value =>
                value.Name == name &&
                value.ProviderName == providerName &&
                value.ProviderKey == providerKey,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<FeatureValue>> FindAllAsync(
        string name,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(value =>
                value.Name == name &&
                value.ProviderName == providerName &&
                value.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<FeatureValue>> GetListAsync(
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(value =>
                value.ProviderName == providerName &&
                value.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task DeleteAsync(
        string name,
        string providerName,
        CancellationToken cancellationToken = default
    )
    {
        await DeleteAsync(
            value => value.Name == name && value.ProviderName == providerName,
            autoSave: true,
            cancellationToken: cancellationToken
        );
    }
}
