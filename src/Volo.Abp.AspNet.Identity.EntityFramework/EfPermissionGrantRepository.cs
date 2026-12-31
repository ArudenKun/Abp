using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity.EntityFramework;

public class EfPermissionGrantRepository<TDbContext> :
    EfRepository<TDbContext, PermissionGrant, Guid>,
    IPermissionGrantRepository
    where TDbContext : DbContext
{
    public EfPermissionGrantRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<PermissionGrant?> FindAsync(
        string name,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            grant => grant.Name == name &&
                     grant.ProviderName == providerName &&
                     grant.ProviderKey == providerKey,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<PermissionGrant>> GetListByPermissionNameAsync(
        string name,
        string providerName,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant => grant.Name == name && grant.ProviderName == providerName)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<PermissionGrant>> GetListAsync(
        string[] names,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        if (names == null || names.Length == 0)
        {
            return new List<PermissionGrant>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                names.Contains(grant.Name) &&
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<PermissionGrant>> GetListAsync(
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
