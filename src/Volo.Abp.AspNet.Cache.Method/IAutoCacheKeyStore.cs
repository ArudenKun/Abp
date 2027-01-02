using System;
using System.Collections.Generic;

namespace Volo.Abp.AspNet.Cache.Method;

public interface IAutoCacheKeyStore
{
    void AddCacheKey(Type entityType, Guid? tenantId, string bucketKey, string cacheKey);

    IReadOnlyList<AutoCacheKeyBucket> GetBuckets(
        Type entityType,
        Guid? tenantId,
        bool allTenants,
        string? entityKey,
        bool allBuckets
    );

    void RemoveCacheKeys(
        Type entityType,
        Guid? tenantId,
        string bucketKey,
        IEnumerable<string> cacheKeys
    );

    void Clear();
}

public class AutoCacheKeyBucket
{
    public Type EntityType { get; set; } = null!;

    public Guid? TenantId { get; set; }

    public string BucketKey { get; set; } = AutoCacheConstants.AllBucketsKey;

    public IReadOnlyCollection<string> CacheKeys { get; set; } = Array.Empty<string>();

    public AutoCacheKeyBucket()
    {
    }

    public AutoCacheKeyBucket(
        Type entityType,
        Guid? tenantId,
        string bucketKey,
        IReadOnlyCollection<string> cacheKeys
    )
    {
        EntityType = entityType;
        TenantId = tenantId;
        BucketKey = bucketKey;
        CacheKeys = cacheKeys;
    }
}
