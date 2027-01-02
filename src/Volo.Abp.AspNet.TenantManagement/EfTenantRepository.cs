using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Threading;

namespace Volo.Abp.TenantManagement;

public class EfTenantRepository<TDbContext> :
    EfRepository<TDbContext, Tenant, Guid>,
    ITenantRepository
    where TDbContext : DbContext
{
    public EfTenantRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<Tenant?> FindByNameAsync(
        string normalizedName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        var tenant = await query.FirstOrDefaultAsync(
            x => x.NormalizedName == normalizedName,
            GetCancellationToken(cancellationToken)
        );
        if (tenant != null && includeDetails)
        {
            await LoadConnectionStringsAsync(tenant, cancellationToken);
        }

        return tenant;
    }

    public virtual Tenant? FindByName(string normalizedName, bool includeDetails = true)
    {
        return AsyncHelper.RunSync(() => FindByNameAsync(normalizedName, includeDetails));
    }

    public virtual Tenant? FindById(Guid id, bool includeDetails = true)
    {
        return AsyncHelper.RunSync(() => FindByIdAsync(id, includeDetails));
    }

    public override Task<Tenant?> FindAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        return FindByIdAsync(id, includeDetails, cancellationToken);
    }

    protected virtual async Task<Tenant?> FindByIdAsync(
        Guid id,
        bool includeDetails,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        var tenant = await query.FirstOrDefaultAsync(
            x => x.Id == id,
            GetCancellationToken(cancellationToken)
        );
        if (tenant != null && includeDetails)
        {
            await LoadConnectionStringsAsync(tenant, cancellationToken);
        }

        return tenant;
    }

    public virtual async Task<List<Tenant>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        query = ApplySorting(query, sorting);
        var tenants = await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

        if (includeDetails && tenants.Count > 0)
        {
            await LoadConnectionStringsAsync(tenants, cancellationToken);
        }

        return tenants;
    }

    public override async Task<List<Tenant>> GetListAsync(
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var tenants = await base.GetListAsync(includeDetails, cancellationToken);
        if (includeDetails && tenants.Count > 0)
        {
            await LoadConnectionStringsAsync(tenants, cancellationToken);
        }

        return tenants;
    }

    public virtual async Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public override async Task<Tenant> InsertAsync(
        Tenant entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default
    )
    {
        var result = await base.InsertAsync(entity, autoSave: false, cancellationToken);
        await SyncConnectionStringsAsync(entity, cancellationToken);
        if (autoSave)
        {
            var dbContext = await GetDbContextAsync(cancellationToken);
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }

        return result;
    }

    public override async Task<Tenant> UpdateAsync(
        Tenant entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default
    )
    {
        var result = await base.UpdateAsync(entity, autoSave: false, cancellationToken);
        await SyncConnectionStringsAsync(entity, cancellationToken);
        if (autoSave)
        {
            var dbContext = await GetDbContextAsync(cancellationToken);
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }

        return result;
    }

    public override async Task DeleteAsync(
        Tenant entity,
        bool autoSave = false,
        CancellationToken cancellationToken = default
    )
    {
        await base.DeleteAsync(entity, autoSave: false, cancellationToken);
        if (autoSave)
        {
            var dbContext = await GetDbContextAsync(cancellationToken);
            await dbContext.SaveChangesAsync(GetCancellationToken(cancellationToken));
        }
    }

    protected virtual async Task LoadConnectionStringsAsync(
        Tenant tenant,
        CancellationToken cancellationToken = default
    )
    {
        await LoadConnectionStringsAsync(new[] { tenant }, cancellationToken);
    }

    protected virtual async Task LoadConnectionStringsAsync(
        IReadOnlyList<Tenant> tenants,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var tenantIds = tenants.Select(x => x.Id).Distinct().ToList();
        var connectionStrings = await dbContext
            .Set<TenantConnectionString>()
            .AsNoTracking()
            .Where(x => tenantIds.Contains(x.TenantId))
            .ToListAsync(GetCancellationToken(cancellationToken));

        var lookup = connectionStrings.ToLookup(x => x.TenantId);
        foreach (var tenant in tenants)
        {
            tenant.ConnectionStrings = lookup[tenant.Id].ToList();
        }
    }

    protected virtual async Task SyncConnectionStringsAsync(
        Tenant entity,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        var connectionSet = dbContext.Set<TenantConnectionString>();
        var existing = await connectionSet
            .Where(x => x.TenantId == entity.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
        var desired = entity.ConnectionStrings ?? new List<TenantConnectionString>();
        var desiredByName = desired.ToDictionary(x => x.Name, StringComparer.Ordinal);

        foreach (var connection in existing)
        {
            if (!desiredByName.TryGetValue(connection.Name, out var target))
            {
                connectionSet.Remove(connection);
                continue;
            }

            if (!string.Equals(connection.Value, target.Value, StringComparison.Ordinal))
            {
                connection.SetValue(target.Value);
                dbContext.Entry(connection).State = EntityState.Modified;
            }
        }

        var existingNames = new HashSet<string>(
            existing.Select(x => x.Name),
            StringComparer.Ordinal
        );
        foreach (var connection in desired)
        {
            if (existingNames.Contains(connection.Name))
            {
                continue;
            }

            connection.TenantId = entity.Id;
            connectionSet.Add(connection);
        }
    }

    protected virtual IQueryable<Tenant> ApplyFilter(IQueryable<Tenant> query, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        var normalizedFilter = filter!.ToUpper();
        return query.Where(tenant => tenant.NormalizedName.Contains(normalizedFilter));
    }

    protected virtual IQueryable<Tenant> ApplySorting(IQueryable<Tenant> query, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(tenant => tenant.Name);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        if (field == "name")
        {
            return descending
                ? query.OrderByDescending(x => x.Name)
                : query.OrderBy(x => x.Name);
        }

        return query.OrderBy(tenant => tenant.Name);
    }
}
