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

public class EfResourcePermissionGrantRepository<TDbContext> :
    EfRepository<TDbContext, ResourcePermissionGrant, Guid>,
    IResourcePermissionGrantRepository
    where TDbContext : DbContext
{
    public EfResourcePermissionGrantRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<ResourcePermissionGrant?> FindAsync(
        string name,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.Name == name &&
                grant.ResourceName == resourceName &&
                grant.ResourceKey == resourceKey &&
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .OrderBy(grant => grant.Id)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ResourcePermissionGrant>> GetListAsync(
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.ResourceName == resourceName &&
                grant.ResourceKey == resourceKey &&
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ResourcePermissionGrant>> GetListAsync(
        string[] names,
        string resourceName,
        string resourceKey,
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        if (names == null || names.Length == 0)
        {
            return new List<ResourcePermissionGrant>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                names.Contains(grant.Name) &&
                grant.ResourceName == resourceName &&
                grant.ResourceKey == resourceKey &&
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ResourcePermissionGrant>> GetListAsync(
        string providerName,
        string providerKey,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.ProviderName == providerName &&
                grant.ProviderKey == providerKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ResourcePermissionGrant>> GetPermissionsAsync(
        string resourceName,
        string resourceKey,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.ResourceName == resourceName &&
                grant.ResourceKey == resourceKey
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<ResourcePermissionGrant>> GetResourceKeys(
        string resourceName,
        string name,
        CancellationToken cancellationToken = default)
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(grant =>
                grant.ResourceName == resourceName &&
                grant.Name == name
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
