namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Defines how a cached method result is scoped and invalidated.
/// Values are mutually exclusive; combined flag behavior is intentionally not used.
/// </summary>
public enum AutoCacheScope
{
    /// <summary>
    /// Shared by all users within the current tenant. Tenant isolation is provided by
    /// ABP's distributed cache key normalization.
    /// </summary>
    Global,

    /// <summary>
    /// Cached separately for each authenticated user. Anonymous callers share a single
    /// anonymous cache entry.
    /// </summary>
    CurrentUser,

    /// <summary>
    /// Cached separately for authenticated and anonymous callers, but shared by all
    /// authenticated users.
    /// </summary>
    AuthenticatedUser,

    /// <summary>
    /// Entity-oriented invalidation. When entity keys can be extracted from the result
    /// (or configured through <see cref="AutoCacheOptions"/>), only the matching entity
    /// primary-key cache entries are invalidated.
    /// </summary>
    Entity
}
