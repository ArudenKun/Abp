using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheInvalidator : ITransientDependency
{
    private readonly IAutoCacheKeyStore _keyStore;
    private readonly AutoCacheStorage _storage;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IAutoCacheMetrics _metrics;
    private readonly IOptions<AutoCacheOptions> _options;
    private readonly ILogger<AutoCacheInvalidator> _logger;

    public AutoCacheInvalidator(
        IAutoCacheKeyStore keyStore,
        AutoCacheStorage storage,
        IUnitOfWorkManager unitOfWorkManager,
        IAutoCacheMetrics metrics,
        IOptions<AutoCacheOptions> options,
        ILogger<AutoCacheInvalidator> logger
    )
    {
        _keyStore = Check.NotNull(keyStore, nameof(keyStore));
        _storage = Check.NotNull(storage, nameof(storage));
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        _metrics = Check.NotNull(metrics, nameof(metrics));
        _options = Check.NotNull(options, nameof(options));
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public virtual async Task InvalidateAsync(
        Type entityType,
        Guid? tenantId,
        bool allTenants,
        string? entityKey,
        bool allBuckets,
        CancellationToken cancellationToken = default
    )
    {
        if (entityType == null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        var buckets = _keyStore.GetBuckets(
            entityType,
            tenantId,
            allTenants,
            entityKey,
            allBuckets
        );
        if (buckets.Count == 0)
        {
            return;
        }

        var tasks = buckets.Select(bucket =>
            InvalidateBucketAsync(entityType, bucket, cancellationToken)
        );
        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    protected virtual async Task InvalidateBucketAsync(
        Type entityType,
        AutoCacheKeyBucket bucket,
        CancellationToken cancellationToken
    )
    {
        var keys = bucket.CacheKeys.ToArray();
        if (keys.Length == 0)
        {
            return;
        }

        var unitOfWork = _unitOfWorkManager.Current;
        if (unitOfWork != null && !unitOfWork.IsCompleted && !unitOfWork.IsDisposed)
        {
            _storage.MarkRemoved(bucket.TenantId, keys);
            unitOfWork.OnCompleted(
                () => RemoveAndCleanupAsync(entityType, bucket, keys, cancellationToken)
            );
            return;
        }

        await RemoveAndCleanupAsync(entityType, bucket, keys, cancellationToken)
            .ConfigureAwait(false);
    }

    protected virtual async Task RemoveAndCleanupAsync(
        Type entityType,
        AutoCacheKeyBucket bucket,
        string[] keys,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await _storage
                .RemoveManyDirectAsync(bucket.TenantId, keys, cancellationToken)
                .ConfigureAwait(false);

            _keyStore.RemoveCacheKeys(
                entityType,
                bucket.TenantId,
                bucket.BucketKey,
                keys
            );
        }
        catch (Exception exception)
        {
            _metrics.RecordError(
                $"{entityType.FullName}:{bucket.BucketKey}",
                exception
            );
            _logger.LogError(
                exception,
                "Failed to invalidate method cache entries for entity type {EntityType} and tenant {TenantId}.",
                entityType.FullName,
                bucket.TenantId
            );

            if (_options.Value.ThrowOnError)
            {
                throw;
            }
        }
    }
}
