using System;
using Volo.Abp.Caching;

namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Non-generic cache envelope used for all cached method results. The result payload is
/// stored as JSON so the same cache item type can be used for serialization, UoW-local
/// caching and invalidation regardless of the method return type.
/// </summary>
[CacheName(AutoCacheConstants.CacheName)]
public class AutoCacheEntry
{
    public string Payload { get; set; } = "null";

    public DateTimeOffset CachedAt { get; set; } = DateTimeOffset.UtcNow;
}
