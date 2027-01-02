using System;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Marks a virtual method for automatic method-level caching.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class CacheAttribute : Attribute
{
    /// <summary>
    /// Entity types that affect this cached result. When one of these entities changes,
    /// matching cached entries are invalidated automatically.
    /// </summary>
    public Type[] InvalidateOnEntities { get; set; }

    /// <summary>
    /// Cache sharing scope. Default: <see cref="AutoCacheScope.Global"/>.
    /// </summary>
    public AutoCacheScope Scope { get; set; } = AutoCacheScope.Global;

    /// <summary>
    /// Absolute expiration relative to now in milliseconds.
    /// 0 = use the configured default, negative = no absolute expiration.
    /// </summary>
    public long AbsoluteExpirationRelativeToNow { get; set; }

    /// <summary>
    /// Sliding expiration in milliseconds.
    /// 0 = use the configured default, negative = no sliding expiration.
    /// </summary>
    public long SlidingExpiration { get; set; }

    /// <summary>
    /// When true (default), cache operations participate in the current unit of work:
    /// results are written only after the UoW commits and invalidations are removed
    /// after commit. Set to false for immediate cache writes/removals.
    /// </summary>
    public bool ConsiderUow { get; set; } = true;

    /// <summary>
    /// Extra key component used to differentiate cache entries when necessary.
    /// </summary>
    public string? AdditionalCacheKey { get; set; }

    public CacheAttribute(params Type[] invalidateOnEntities)
    {
        if (invalidateOnEntities == null)
        {
            InvalidateOnEntities = Array.Empty<Type>();
            return;
        }

        foreach (var entityType in invalidateOnEntities)
        {
            if (entityType == null)
            {
                throw new ArgumentNullException(nameof(invalidateOnEntities));
            }

            if (!typeof(IEntity).IsAssignableFrom(entityType))
            {
                throw new ArgumentException(
                    $"Type {entityType.FullName} must implement {typeof(IEntity).FullName}.",
                    nameof(invalidateOnEntities)
                );
            }
        }

        InvalidateOnEntities = invalidateOnEntities;
    }
}
