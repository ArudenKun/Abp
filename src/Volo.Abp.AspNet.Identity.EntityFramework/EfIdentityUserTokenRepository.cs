using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityUserTokenRepository<TDbContext> :
    EfRepository<TDbContext, IdentityUserToken>,
    IIdentityUserTokenRepository
    where TDbContext : DbContext
{
    public EfIdentityUserTokenRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityUserToken?> FindAsync(
        Guid userId,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            x => x.UserId == userId && x.LoginProvider == loginProvider && x.Name == name,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityUserToken>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.LoginProvider)
            .ThenBy(x => x.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
