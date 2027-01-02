using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Thread-safe process-local key registry. It is suitable for the default single-server
/// deployment. Distributed deployments can replace <see cref="IAutoCacheKeyStore"/>.
/// </summary>
public class InMemoryAutoCacheKeyStore : IAutoCacheKeyStore, ISingletonDependency
{
    private readonly ConcurrentDictionary<BucketId, ConcurrentDictionary<string, byte>> _buckets =
        new ConcurrentDictionary<BucketId, ConcurrentDictionary<string, byte>>();

    public virtual void AddCacheKey(
        Type entityType,
        Guid? tenantId,
        string bucketKey,
        string cacheKey
    )
    {
        if (entityType == null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        if (string.IsNullOrEmpty(cacheKey))
        {
            return;
        }

        var id = new BucketId(
            entityType,
            ToTenantKey(tenantId),
            string.IsNullOrEmpty(bucketKey) ? AutoCacheConstants.AllBucketsKey : bucketKey
        );
        var keys = _buckets.GetOrAdd(
            id,
            _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal)
        );
        keys[cacheKey] = 0;
    }

    public virtual IReadOnlyList<AutoCacheKeyBucket> GetBuckets(
        Type entityType,
        Guid? tenantId,
        bool allTenants,
        string? entityKey,
        bool allBuckets
    )
    {
        if (entityType == null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        var tenantKey = ToTenantKey(tenantId);
        var entityBucketKey =
            string.IsNullOrEmpty(entityKey)
                ? null
                : AutoCacheConstants.EntityKeyBucketPrefix + entityKey;

        var result = new List<AutoCacheKeyBucket>();
        foreach (var pair in _buckets.ToArray())
        {
            if (pair.Key.EntityType != entityType)
            {
                continue;
            }

            if (!allTenants && pair.Key.TenantKey != tenantKey)
            {
                continue;
            }

            if (
                !allBuckets
                && pair.Key.BucketKey != AutoCacheConstants.AllBucketsKey
                && (entityBucketKey == null || pair.Key.BucketKey != entityBucketKey)
            )
            {
                continue;
            }

            var keys = pair.Value.Keys.ToArray();
            if (keys.Length == 0)
            {
                continue;
            }

            result.Add(
                new AutoCacheKeyBucket(
                    entityType,
                    FromTenantKey(pair.Key.TenantKey),
                    pair.Key.BucketKey,
                    keys
                )
            );
        }

        return result;
    }

    public virtual void RemoveCacheKeys(
        Type entityType,
        Guid? tenantId,
        string bucketKey,
        IEnumerable<string> cacheKeys
    )
    {
        if (entityType == null)
        {
            throw new ArgumentNullException(nameof(entityType));
        }

        if (cacheKeys == null)
        {
            return;
        }

        var id = new BucketId(
            entityType,
            ToTenantKey(tenantId),
            string.IsNullOrEmpty(bucketKey) ? AutoCacheConstants.AllBucketsKey : bucketKey
        );

        if (!_buckets.TryGetValue(id, out var keys))
        {
            return;
        }

        foreach (var cacheKey in cacheKeys)
        {
            keys.TryRemove(cacheKey, out _);
        }

        if (keys.IsEmpty)
        {
            ((ICollection<KeyValuePair<BucketId, ConcurrentDictionary<string, byte>>>)_buckets)
                .Remove(new KeyValuePair<BucketId, ConcurrentDictionary<string, byte>>(id, keys));
        }
    }

    public virtual void Clear()
    {
        _buckets.Clear();
    }

    private static Guid ToTenantKey(Guid? tenantId)
    {
        return tenantId ?? Guid.Empty;
    }

    private static Guid? FromTenantKey(Guid tenantKey)
    {
        return tenantKey == Guid.Empty ? (Guid?)null : tenantKey;
    }

    private readonly struct BucketId : IEquatable<BucketId>
    {
        public Type EntityType { get; }

        public Guid TenantKey { get; }

        public string BucketKey { get; }

        public BucketId(Type entityType, Guid tenantKey, string bucketKey)
        {
            EntityType = entityType;
            TenantKey = tenantKey;
            BucketKey = bucketKey;
        }

        public bool Equals(BucketId other)
        {
            return EntityType == other.EntityType
                && TenantKey == other.TenantKey
                && string.Equals(BucketKey, other.BucketKey, StringComparison.Ordinal);
        }

        public override bool Equals(object? obj)
        {
            return obj is BucketId other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = EntityType.GetHashCode();
                hash = (hash * 397) ^ TenantKey.GetHashCode();
                hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(BucketKey);
                return hash;
            }
        }
    }
}
