using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityUserPasskeyRepository<TDbContext> :
    EfRepository<TDbContext, IdentityUserPasskey>,
    IIdentityUserPasskeyRepository
    where TDbContext : DbContext
{
    public EfIdentityUserPasskeyRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityUserPasskey?> FindByCredentialIdAsync(
        byte[] credentialId,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            x => x.CredentialId == credentialId,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityUserPasskey>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(x => x.UserId == userId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task DeleteAsync(
        Guid userId,
        byte[] credentialId,
        CancellationToken cancellationToken = default
    )
    {
        await base.DeleteAsync(x => x.UserId == userId && x.CredentialId == credentialId);
    }

    public virtual async Task DeleteAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        await base.DeleteAsync(x => x.UserId == userId);
    }
}
