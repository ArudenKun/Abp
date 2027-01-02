using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityUserPasswordHistoryRepository<TDbContext> :
    EfRepository<TDbContext, IdentityUserPasswordHistory>,
    IIdentityUserPasswordHistoryRepository
    where TDbContext : DbContext
{
    public EfIdentityUserPasswordHistoryRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<List<IdentityUserPasswordHistory>> GetListAsync(
        Guid userId,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> IsPasswordUsedBeforeAsync(
        Guid userId,
        string passwordHash,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.AnyAsync(
            x => x.UserId == userId && x.Password == passwordHash,
            GetCancellationToken(cancellationToken)
        );
    }
}
