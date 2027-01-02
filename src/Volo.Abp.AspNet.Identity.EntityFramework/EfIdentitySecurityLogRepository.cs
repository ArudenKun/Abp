using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.Identity.EntityFramework;

public class EfIdentitySecurityLogRepository<TDbContext> :
    EfRepository<TDbContext, IdentitySecurityLog, Guid>,
    IIdentitySecurityLogRepository
    where TDbContext : DbContext
{
    public EfIdentitySecurityLogRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public virtual async Task<IdentitySecurityLog?> GetByUserIdAsync(
        Guid userId,
        Guid? tenantId = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = await GetQueryableAsync();
        query = query.Where(x => x.UserId == userId);
        if (tenantId.HasValue)
        {
            query = query.Where(x => x.TenantId == tenantId);
        }

        return await query
            .OrderByDescending(x => x.CreationTime)
            .FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<long> GetCountAsync(
        DateTime? startTime = null,
        DateTime? endTime = null,
        string? applicationName = null,
        string? identity = null,
        string? action = null,
        Guid? userId = null,
        string? userName = null,
        string? clientId = null,
        string? clientIpAddress = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilters(
            await GetQueryableAsync(),
            startTime,
            endTime,
            applicationName,
            identity,
            action,
            userId,
            userName,
            clientId,
            clientIpAddress,
            correlationId
        );
        return await query.LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public virtual async Task<List<IdentitySecurityLog>> GetListAsync(
        string? sorting = null,
        int maxResultCount = 50,
        int skipCount = 0,
        DateTime? startTime = null,
        DateTime? endTime = null,
        string? applicationName = null,
        string? identity = null,
        string? action = null,
        Guid? userId = null,
        string? userName = null,
        string? clientId = null,
        string? clientIpAddress = null,
        string? correlationId = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        var query = ApplyFilters(
            await GetQueryableAsync(),
            startTime,
            endTime,
            applicationName,
            identity,
            action,
            userId,
            userName,
            clientId,
            clientIpAddress,
            correlationId
        );
        query = ApplySorting(query, sorting);
        return await query
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    protected virtual IQueryable<IdentitySecurityLog> ApplyFilters(
        IQueryable<IdentitySecurityLog> query,
        DateTime? startTime,
        DateTime? endTime,
        string? applicationName,
        string? identity,
        string? action,
        Guid? userId,
        string? userName,
        string? clientId,
        string? clientIpAddress,
        string? correlationId
    )
    {
        if (startTime.HasValue)
        {
            query = query.Where(x => x.CreationTime >= startTime.Value);
        }

        if (endTime.HasValue)
        {
            query = query.Where(x => x.CreationTime <= endTime.Value);
        }

        if (!string.IsNullOrWhiteSpace(applicationName))
        {
            query = query.Where(x => x.ApplicationName == applicationName);
        }

        if (!string.IsNullOrWhiteSpace(identity))
        {
            query = query.Where(x => x.Identity == identity);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(x => x.Action == action);
        }

        if (userId.HasValue)
        {
            query = query.Where(x => x.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(userName))
        {
            query = query.Where(x => x.UserName == userName);
        }

        if (!string.IsNullOrWhiteSpace(clientId))
        {
            query = query.Where(x => x.ClientId == clientId);
        }

        if (!string.IsNullOrWhiteSpace(clientIpAddress))
        {
            query = query.Where(x => x.ClientIpAddress == clientIpAddress);
        }

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            query = query.Where(x => x.CorrelationId == correlationId);
        }

        return query;
    }

    protected virtual IQueryable<IdentitySecurityLog> ApplySorting(
        IQueryable<IdentitySecurityLog> query,
        string? sorting
    )
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderByDescending(x => x.CreationTime);
        }

        var tokens = sorting!.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var field = tokens[0].ToLowerInvariant();
        var descending = tokens.Length > 1 &&
                         string.Equals(tokens[1], "desc", StringComparison.OrdinalIgnoreCase);

        switch (field)
        {
            case "action":
                return descending ? query.OrderByDescending(x => x.Action) : query.OrderBy(x => x.Action);
            case "username":
                return descending ? query.OrderByDescending(x => x.UserName) : query.OrderBy(x => x.UserName);
            case "creationtime":
                return descending
                    ? query.OrderByDescending(x => x.CreationTime)
                    : query.OrderBy(x => x.CreationTime);
            default:
                return query.OrderByDescending(x => x.CreationTime);
        }
    }
}
