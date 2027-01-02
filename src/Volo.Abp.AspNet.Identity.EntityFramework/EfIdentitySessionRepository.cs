using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentitySessionRepository<TDbContext> :
    EfRepository<TDbContext, IdentitySession, Guid>,
    IIdentitySessionRepository
    where TDbContext : DbContext
{
    public EfIdentitySessionRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentitySession?> FindAsync(
        string sessionId,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.FirstOrDefaultAsync(
            x => x.SessionId == sessionId,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<IdentitySession> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default
    )
    {
        var session = await FindAsync(sessionId, cancellationToken);
        if (session == null)
        {
            throw new EntityNotFoundException(typeof(IdentitySession), sessionId);
        }

        return session;
    }

    public virtual async Task<bool> ExistAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.AnyAsync(x => x.Id == id, GetCancellationToken(cancellationToken));
    }

    public virtual async Task<bool> ExistAsync(
        string sessionId,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        return await query.AnyAsync(
            x => x.SessionId == sessionId,
            GetCancellationToken(cancellationToken)
        );
    }

    public virtual async Task<List<IdentitySession>> GetListAsync(
        string? sorting = null,
        int maxResultCount = 50,
        int skipCount = 0,
        Guid? userId = null,
        string? device = null,
        string? clientId = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilters(await GetQueryableAsync(), userId, device, clientId);
        query = ApplySorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        Guid? userId = null,
        string? device = null,
        string? clientId = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilters(await GetQueryableAsync(), userId, device, clientId);
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task DeleteAllAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        await DeleteAsync(x =>
            x.UserId == userId && (tenantId == null || x.TenantId == tenantId)
        );
    }

    public virtual async Task DeleteAllAsync(
        Guid userId,
        string device,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        await DeleteAsync(x =>
            x.UserId == userId &&
            x.Device == device &&
            (tenantId == null || x.TenantId == tenantId)
        );
    }

    public virtual async Task DeleteAllAsync(
        TimeSpan inactiveDuration,
        CancellationToken cancellationToken = default
    )
    {
        var threshold = DateTime.Now.Subtract(inactiveDuration);
        await DeleteAsync(x =>
            (x.LastAccessed == null && x.SignedIn < threshold) ||
            (x.LastAccessed != null && x.LastAccessed < threshold)
        );
    }

    protected virtual IQueryable<IdentitySession> ApplyFilters(
        IQueryable<IdentitySession> query,
        Guid? userId,
        string? device,
        string? clientId
    )
    {
        if (userId.HasValue)
        {
            query = query.Where(x => x.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(device))
        {
            query = query.Where(x => x.Device == device);
        }

        if (!string.IsNullOrWhiteSpace(clientId))
        {
            query = query.Where(x => x.ClientId == clientId);
        }

        return query;
    }

    protected virtual IQueryable<IdentitySession> ApplySorting(
        IQueryable<IdentitySession> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderByDescending(x => x.SignedIn);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "device":
                return descending ? query.OrderByDescending(x => x.Device) : query.OrderBy(x => x.Device);
            case "signedin":
                return descending ? query.OrderByDescending(x => x.SignedIn) : query.OrderBy(x => x.SignedIn);
            default:
                return query.OrderByDescending(x => x.SignedIn);
        }
    }
}
