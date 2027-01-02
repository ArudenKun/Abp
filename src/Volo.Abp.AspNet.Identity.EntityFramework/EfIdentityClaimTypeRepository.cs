using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityClaimTypeRepository<TDbContext> :
    EfRepository<TDbContext, IdentityClaimType, Guid>,
    IIdentityClaimTypeRepository
    where TDbContext : DbContext
{
    public EfIdentityClaimTypeRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<bool> AnyAsync(
        string name,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.AnyAsync(
            x => x.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityClaimType>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        query = ApplySorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityClaimType>> GetListByNamesAsync(
        IEnumerable<string> names,
        CancellationToken cancellationToken = default
    )
    {
        var nameList = names.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToArray();
        if (nameList.Length == 0)
        {
            return new List<IdentityClaimType>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(x => nameList.Contains(x.Name))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<IdentityClaimType> ApplyFilter(
        IQueryable<IdentityClaimType> query,
        string? filter
    )
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        return query.Where(x =>
            x.Name.Contains(filter) || (x.Description != null && x.Description.Contains(filter))
        );
    }

    protected virtual IQueryable<IdentityClaimType> ApplySorting(
        IQueryable<IdentityClaimType> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(x => x.Name);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "name":
                return descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
            case "creationtime":
                return descending
                    ? query.OrderByDescending(x => x.CreationTime)
                    : query.OrderBy(x => x.CreationTime);
            default:
                return query.OrderBy(x => x.Name);
        }
    }
}
