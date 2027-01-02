using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityUserDelegationRepository<TDbContext> :
    EfRepository<TDbContext, IdentityUserDelegation, Guid>,
    IIdentityUserDelegationRepository
    where TDbContext : DbContext
{
    public EfIdentityUserDelegationRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityUserDelegation?> FindActiveDelegationByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTime.Now;
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            x => x.Id == id && x.StartTime <= now && x.EndTime >= now,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityUserDelegation>> GetActiveDelegationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var now = DateTime.Now;
        var query = await GetQueryableAsync();
        return await query
            .Where(x => x.SourceUserId == userId && x.StartTime <= now && x.EndTime >= now)
            .OrderByDescending(x => x.StartTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityUserDelegation>> GetListAsync(
        Guid? sourceUserId = null,
        Guid? targetUserId = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        if (sourceUserId.HasValue)
        {
            query = query.Where(x => x.SourceUserId == sourceUserId);
        }

        if (targetUserId.HasValue)
        {
            query = query.Where(x => x.TargetUserId == targetUserId);
        }

        return await query
            .OrderByDescending(x => x.StartTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
