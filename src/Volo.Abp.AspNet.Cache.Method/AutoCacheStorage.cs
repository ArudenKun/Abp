using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Performs cache storage operations and manages UoW-local values plus post-commit writes.
/// </summary>
public class AutoCacheStorage : ITransientDependency
{
    private const string UnitOfWorkCacheItemKey = "AbpAspNetCache.Method";

    private readonly IDistributedCache<AutoCacheEntry> _cache;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentTenant _currentTenant;
    private readonly IAutoCacheMetrics _metrics;
    private readonly IOptions<AutoCacheOptions> _options;
    private readonly ILogger<AutoCacheStorage> _logger;

    public AutoCacheStorage(
        IDistributedCache<AutoCacheEntry> cache,
        IUnitOfWorkManager unitOfWorkManager,
        ICurrentTenant currentTenant,
        IAutoCacheMetrics metrics,
        IOptions<AutoCacheOptions> options,
        ILogger<AutoCacheStorage> logger
    )
    {
        _cache = Check.NotNull(cache, nameof(cache));
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        _currentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        _metrics = Check.NotNull(metrics, nameof(metrics));
        _options = Check.NotNull(options, nameof(options));
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public virtual async Task<AutoCacheEntry?> GetAsync(
        string cacheKey,
        bool considerUow,
        CancellationToken cancellationToken = default
    )
    {
        var unitOfWork = _unitOfWorkManager.Current;
        if (considerUow && IsActive(unitOfWork))
        {
            var state = TryGetState(unitOfWork!);
            if (state != null)
            {
                var localKey = CreateLocalKey(_currentTenant.Id, cacheKey);
                lock (state)
                {
                    if (state.Items.TryGetValue(localKey, out var item))
                    {
                        if (item.IsRemoved)
                        {
                            return null;
                        }

                        if (item.HasEntry)
                        {
                            return item.Entry;
                        }
                    }
                }
            }
        }

        return await _cache
            .GetAsync(cacheKey, hideErrors: false, considerUow: false, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Stores a cache entry. Returns true when the write was deferred until UoW completion.
    /// </summary>
    public virtual async Task<bool> SetAsync(
        string cacheKey,
        AutoCacheEntry entry,
        DistributedCacheEntryOptions options,
        bool considerUow,
        CancellationToken cancellationToken = default
    )
    {
        var unitOfWork = _unitOfWorkManager.Current;
        if (considerUow && IsActive(unitOfWork))
        {
            var state = GetOrCreateState(unitOfWork!);
            var tenantId = _currentTenant.Id;
            var localKey = CreateLocalKey(tenantId, cacheKey);

            lock (state)
            {
                if (!state.Items.TryGetValue(localKey, out var item))
                {
                    item = new StateItem
                    {
                        TenantId = tenantId,
                        CacheKey = cacheKey
                    };
                    state.Items[localKey] = item;
                }

                item.HasEntry = true;
                item.IsRemoved = false;
                item.Entry = entry;
                item.Options = options;

                if (!state.FlushScheduled)
                {
                    state.FlushScheduled = true;
                    unitOfWork!.OnCompleted(() => FlushAsync(state));
                }
            }

            return true;
        }

        await _cache
            .SetAsync(
                cacheKey,
                entry,
                options,
                hideErrors: false,
                considerUow: false,
                cancellationToken
            )
            .ConfigureAwait(false);
        return false;
    }

    public virtual void MarkRemoved(Guid? tenantId, IEnumerable<string> cacheKeys)
    {
        var unitOfWork = _unitOfWorkManager.Current;
        if (!IsActive(unitOfWork))
        {
            return;
        }

        var state = GetOrCreateState(unitOfWork!);
        lock (state)
        {
            foreach (var cacheKey in cacheKeys)
            {
                var localKey = CreateLocalKey(tenantId, cacheKey);
                if (!state.Items.TryGetValue(localKey, out var item))
                {
                    item = new StateItem
                    {
                        TenantId = tenantId,
                        CacheKey = cacheKey
                    };
                    state.Items[localKey] = item;
                }

                item.IsRemoved = true;
                item.HasEntry = false;
                item.Entry = null;
            }
        }
    }

    public virtual async Task RemoveManyDirectAsync(
        Guid? tenantId,
        IEnumerable<string> cacheKeys,
        CancellationToken cancellationToken = default
    )
    {
        var keys = cacheKeys as IList<string> ?? cacheKeys.ToList();
        if (keys.Count == 0)
        {
            return;
        }

        using (_currentTenant.Change(tenantId))
        {
            await _cache
                .RemoveManyAsync(
                    keys,
                    hideErrors: false,
                    considerUow: false,
                    cancellationToken
                )
                .ConfigureAwait(false);
        }
    }

    public virtual IUnitOfWork? GetCurrentUnitOfWork()
    {
        return _unitOfWorkManager.Current;
    }

    public virtual bool IsCurrentUnitOfWorkActive()
    {
        return IsActive(_unitOfWorkManager.Current);
    }

    private static bool IsActive(IUnitOfWork? unitOfWork)
    {
        return unitOfWork != null && !unitOfWork.IsCompleted && !unitOfWork.IsDisposed;
    }

    private async Task FlushAsync(UnitOfWorkState state)
    {
        List<StateItem> items;
        lock (state)
        {
            items = state.Items.Values
                .Where(x => x.HasEntry && !x.IsRemoved && x.Entry != null)
                .ToList();
        }

        foreach (var item in items)
        {
            try
            {
                using (_currentTenant.Change(item.TenantId))
                {
                    await _cache
                        .SetAsync(
                            item.CacheKey,
                            item.Entry!,
                            item.Options ?? new DistributedCacheEntryOptions(),
                            hideErrors: false,
                            considerUow: false
                        )
                        .ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                _metrics.RecordError(item.CacheKey, exception);
                _logger.LogError(
                    exception,
                    "Failed to write method cache entry {CacheKey} after unit of work completion.",
                    item.CacheKey
                );

                if (_options.Value.ThrowOnError)
                {
                    throw;
                }
            }
        }
    }

    private static string CreateLocalKey(Guid? tenantId, string cacheKey)
    {
        return (tenantId.HasValue ? tenantId.Value.ToString("N") : "host") + ":" + cacheKey;
    }

    private static UnitOfWorkState? TryGetState(IUnitOfWork unitOfWork)
    {
        if (
            unitOfWork.Items.TryGetValue(UnitOfWorkCacheItemKey, out var value)
            && value is UnitOfWorkState state
        )
        {
            return state;
        }

        return null;
    }

    private static UnitOfWorkState GetOrCreateState(IUnitOfWork unitOfWork)
    {
        lock (unitOfWork.Items)
        {
            if (
                unitOfWork.Items.TryGetValue(UnitOfWorkCacheItemKey, out var existing)
                && existing is UnitOfWorkState existingState
            )
            {
                return existingState;
            }

            var state = new UnitOfWorkState();
            unitOfWork.Items[UnitOfWorkCacheItemKey] = state;
            return state;
        }
    }

    private sealed class UnitOfWorkState
    {
        public Dictionary<string, StateItem> Items { get; } =
            new Dictionary<string, StateItem>(StringComparer.Ordinal);

        public bool FlushScheduled { get; set; }
    }

    private sealed class StateItem
    {
        public Guid? TenantId { get; set; }

        public string CacheKey { get; set; } = string.Empty;

        public bool HasEntry { get; set; }

        public bool IsRemoved { get; set; }

        public AutoCacheEntry? Entry { get; set; }

        public DistributedCacheEntryOptions? Options { get; set; }
    }
}
