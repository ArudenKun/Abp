using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentityLinkUserRepository<TDbContext> :
    EfRepository<TDbContext, IdentityLinkUser, Guid>,
    IIdentityLinkUserRepository
    where TDbContext : DbContext
{
    public EfIdentityLinkUserRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentityLinkUser?> FindAsync(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            CreateExpression(source, target),
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentityLinkUser>> GetListAsync(
        IdentityLinkUserInfo source,
        List<IdentityLinkUserInfo> targets,
        CancellationToken cancellationToken = default
    )
    {
        if (targets == null || targets.Count == 0)
        {
            return new List<IdentityLinkUser>();
        }

        var query = await GetQueryableAsync();
        var sourceMatches = query.Where(x =>
            x.SourceUserId == source.UserId &&
            x.SourceTenantId == source.TenantId
        );
        var targetMatches = query.Where(x =>
            x.TargetUserId == source.UserId &&
            x.TargetTenantId == source.TenantId
        );

        var result = new List<IdentityLinkUser>();
        var all = await sourceMatches
            .Concat(targetMatches)
            .ToListAsync(GetCancellationToken(cancellationToken));

        foreach (var link in all)
        {
            var sourceInfo = new IdentityLinkUserInfo(link.SourceUserId, link.SourceTenantId);
            var targetInfo = new IdentityLinkUserInfo(link.TargetUserId, link.TargetTenantId);
            if (targets.Any(x => AreEqual(x, sourceInfo) || AreEqual(x, targetInfo)))
            {
                result.Add(link);
            }
        }

        return result;
    }

    public virtual async Task<List<IdentityLinkUser>> GetListAsync(
        IdentityLinkUserInfo user,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .Where(x =>
                (x.SourceUserId == user.UserId && x.SourceTenantId == user.TenantId) ||
                (x.TargetUserId == user.UserId && x.TargetTenantId == user.TenantId)
            )
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentityLinkUser>> GetListAsync(
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query
            .OrderByDescending(x => x.Id)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task DeleteAsync(
        IdentityLinkUserInfo user,
        CancellationToken cancellationToken = default
    )
    {
        await base.DeleteAsync(x =>
            (x.SourceUserId == user.UserId && x.SourceTenantId == user.TenantId) ||
            (x.TargetUserId == user.UserId && x.TargetTenantId == user.TenantId)
        );
    }

    protected static Expression<Func<IdentityLinkUser, bool>> CreateExpression(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target
    )
    {
        return x =>
            ((x.SourceUserId == source.UserId && x.SourceTenantId == source.TenantId) &&
             (x.TargetUserId == target.UserId && x.TargetTenantId == target.TenantId)) ||
            ((x.SourceUserId == target.UserId && x.SourceTenantId == target.TenantId) &&
             (x.TargetUserId == source.UserId && x.TargetTenantId == source.TenantId));
    }

    protected static bool AreEqual(IdentityLinkUserInfo left, IdentityLinkUserInfo right)
    {
        return left.UserId == right.UserId && left.TenantId == right.TenantId;
    }
}
