using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityRoleRepository<TDbContext> :
    EfRepository<TDbContext, IdentityRole, Guid>,
    IIdentityRoleRepository
    where TDbContext : DbContext
{
    public EfIdentityRoleRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityRole?> FindByNormalizedNameAsync(
        string normalizedName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            role => role.NormalizedName == normalizedName,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityRole>> GetListAsync(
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
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilter(await GetQueryableAsync(), filter);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityRole>> GetListByNamesAsync(
        IEnumerable<string> names,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedNames = names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(IdentityUser.Normalize)
            .Distinct()
            .ToArray();

        if (normalizedNames.Length == 0)
        {
            return new List<IdentityRole>();
        }

        var query = await GetQueryableAsync();
        return await query
            .Where(role => normalizedNames.Contains(role.NormalizedName))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<string?> FindRoleNameByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var dbContext = await GetDbContextAsync(cancellationToken);
        return await dbContext
            .Set<IdentityRole>()
            .AsNoTracking()
            .Where(role => role.Id == id)
            .Select(role => role.Name)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<IdentityRole> ApplyFilter(
        IQueryable<IdentityRole> query,
        string? filter
    )
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return query;
        }

        var normalizedFilter = filter!.ToUpper();
        return query.Where(role => role.NormalizedName.Contains(normalizedFilter));
    }

    protected virtual IQueryable<IdentityRole> ApplySorting(
        IQueryable<IdentityRole> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(role => role.Name);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        if (field == "name")
        {
            return descending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);
        }

        return query.OrderBy(role => role.Name);
    }
}
