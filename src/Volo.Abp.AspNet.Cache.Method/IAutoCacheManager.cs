using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.AspNet.Cache.Method;

public interface IAutoCacheManager
{
    Task<TResult> GetOrAddAsync<TResult>(
        object? caller,
        Func<Task<TResult>> func,
        object?[]? parameters = null,
        Func<DistributedCacheEntryOptions>? optionsFactory = null,
        Type[]? invalidateOnEntities = null,
        AutoCacheScope scope = AutoCacheScope.Global,
        bool considerUow = true,
        string? additionalCacheKey = null,
        [CallerMemberName] string methodName = "",
        CancellationToken cancellationToken = default
    );

    Task InvalidateAsync<TEntity>(
        Guid? tenantId = null,
        bool allTenants = false,
        object?[]? entityKeys = null,
        CancellationToken cancellationToken = default
    )
        where TEntity : class, IEntity;

    Task InvalidateAsync(
        Type entityType,
        Guid? tenantId = null,
        bool allTenants = false,
        object?[]? entityKeys = null,
        CancellationToken cancellationToken = default
    );
}
