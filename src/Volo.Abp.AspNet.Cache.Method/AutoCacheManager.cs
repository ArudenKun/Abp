using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.DynamicProxy;
using Volo.Abp.Json;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheManager : IAutoCacheManager, ITransientDependency
{
    private readonly IOptions<AutoCacheOptions> _options;
    private readonly IJsonSerializer _jsonSerializer;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly AutoCacheStorage _storage;
    private readonly AutoCacheInvalidator _invalidator;
    private readonly IAutoCacheMetrics _metrics;
    private readonly IAutoCacheKeyStore _keyStore;
    private readonly ILogger<AutoCacheManager> _logger;

    public AutoCacheManager(
        IOptions<AutoCacheOptions> options,
        IJsonSerializer jsonSerializer,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        AutoCacheStorage storage,
        AutoCacheInvalidator invalidator,
        IAutoCacheMetrics metrics,
        IAutoCacheKeyStore keyStore,
        ILogger<AutoCacheManager> logger
    )
    {
        _options = Check.NotNull(options, nameof(options));
        _jsonSerializer = Check.NotNull(jsonSerializer, nameof(jsonSerializer));
        _currentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        _currentUser = Check.NotNull(currentUser, nameof(currentUser));
        _storage = Check.NotNull(storage, nameof(storage));
        _invalidator = Check.NotNull(invalidator, nameof(invalidator));
        _metrics = Check.NotNull(metrics, nameof(metrics));
        _keyStore = Check.NotNull(keyStore, nameof(keyStore));
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public virtual async Task<TResult> GetOrAddAsync<TResult>(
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
    )
    {
        Check.NotNull(func, nameof(func));

        var callerType = caller != null ? ProxyHelper.GetUnProxiedType(caller) : GetType();
        var parameterValues = parameters ?? Array.Empty<object?>();
        var descriptor = new AutoCacheCallDescriptor
        {
            MethodIdentity = BuildManualMethodIdentity(callerType, methodName, parameterValues),
            Arguments = parameterValues,
            Scope = scope,
            ConsiderUow = considerUow,
            InvalidateOnEntities = invalidateOnEntities ?? Array.Empty<Type>(),
            AdditionalCacheKey = additionalCacheKey
        };

        return await GetOrAddCoreAsync(
                descriptor,
                func,
                optionsFactory,
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    internal virtual async Task<TResult> GetOrAddForInvocationAsync<TResult>(
        MethodInfo method,
        MethodInfo declaredMethod,
        Type callerType,
        object?[] arguments,
        CacheAttribute attribute,
        Func<Task<TResult>> func,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(method, nameof(method));
        Check.NotNull(declaredMethod, nameof(declaredMethod));
        Check.NotNull(callerType, nameof(callerType));
        Check.NotNull(attribute, nameof(attribute));
        Check.NotNull(func, nameof(func));

        var descriptor = new AutoCacheCallDescriptor
        {
            MethodIdentity = BuildMethodIdentity(callerType, method),
            Arguments = GetArgumentsForKey(method, declaredMethod, callerType, arguments),
            Scope = attribute.Scope,
            ConsiderUow = attribute.ConsiderUow,
            InvalidateOnEntities = attribute.InvalidateOnEntities ?? Array.Empty<Type>(),
            AdditionalCacheKey = attribute.AdditionalCacheKey
        };

        return await GetOrAddCoreAsync(
                descriptor,
                func,
                () => CreateOptionsForAttribute(attribute),
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    public virtual Task InvalidateAsync<TEntity>(
        Guid? tenantId = null,
        bool allTenants = false,
        object?[]? entityKeys = null,
        CancellationToken cancellationToken = default
    )
        where TEntity : class, IEntity
    {
        return InvalidateAsync(
            typeof(TEntity),
            tenantId,
            allTenants,
            entityKeys,
            cancellationToken
        );
    }

    public virtual Task InvalidateAsync(
        Type entityType,
        Guid? tenantId = null,
        bool allTenants = false,
        object?[]? entityKeys = null,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(entityType, nameof(entityType));

        var hasEntityKeys = entityKeys != null && entityKeys.Length > 0;
        var entityKey = hasEntityKeys ? AutoCacheKeyHelper.CreateEntityKey(entityKeys) : null;

        return _invalidator.InvalidateAsync(
            entityType,
            tenantId,
            allTenants,
            entityKey,
            allBuckets: entityKey == null,
            cancellationToken
        );
    }

    private async Task<TResult> GetOrAddCoreAsync<TResult>(
        AutoCacheCallDescriptor descriptor,
        Func<Task<TResult>> func,
        Func<DistributedCacheEntryOptions>? optionsFactory,
        CancellationToken cancellationToken
    )
    {
        var options = _options.Value;
        if (!options.Enabled)
        {
            return await func().ConfigureAwait(false);
        }

        string cacheKey;
        try
        {
            cacheKey = BuildCacheKey<TResult>(descriptor, options);
        }
        catch (Exception exception)
        {
            _metrics.RecordError("(key-generation)", exception);
            _logger.LogWarning(
                exception,
                "Failed to generate a method cache key for {MethodIdentity}.",
                descriptor.MethodIdentity
            );

            if (options.ThrowOnError)
            {
                throw;
            }

            return await func().ConfigureAwait(false);
        }

        AutoCacheEntry? entry;
        try
        {
            entry = await _storage
                .GetAsync(cacheKey, descriptor.ConsiderUow, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            _metrics.RecordError(cacheKey, exception);
            _logger.LogWarning(
                exception,
                "Failed to read method cache entry {CacheKey}. Falling back to method execution.",
                cacheKey
            );

            if (options.ThrowOnError)
            {
                throw;
            }

            return await func().ConfigureAwait(false);
        }

        if (entry != null)
        {
            try
            {
                var cachedResult = _jsonSerializer.Deserialize<TResult>(
                    entry.Payload,
                    camelCase: false
                );

                _metrics.RecordHit(cacheKey);
                RegisterCacheKey(cacheKey, cachedResult, descriptor);
                return cachedResult;
            }
            catch (Exception exception)
            {
                _metrics.RecordError(cacheKey, exception);
                _logger.LogWarning(
                    exception,
                    "Failed to deserialize method cache entry {CacheKey}. Treating it as a miss.",
                    cacheKey
                );

                try
                {
                    await _storage
                        .RemoveManyDirectAsync(
                            _currentTenant.Id,
                            new[] { cacheKey },
                            cancellationToken
                        )
                        .ConfigureAwait(false);
                }
                catch (Exception removeException)
                {
                    _metrics.RecordError(cacheKey, removeException);
                    _logger.LogWarning(
                        removeException,
                        "Failed to remove invalid method cache entry {CacheKey}.",
                        cacheKey
                    );
                }

                if (options.ThrowOnError)
                {
                    throw;
                }
            }
        }

        _metrics.RecordMiss(cacheKey);

        // Method exceptions must propagate unchanged and must never be cached.
        var result = await func().ConfigureAwait(false);

        try
        {
            var cacheEntry = new AutoCacheEntry
            {
                Payload = _jsonSerializer.Serialize(
                    result!,
                    camelCase: false,
                    indented: false
                ),
                CachedAt = DateTimeOffset.UtcNow
            };
            var entryOptions = optionsFactory != null
                ? optionsFactory() ?? new DistributedCacheEntryOptions()
                : CreateDefaultOptions(options);

            var deferred = await _storage
                .SetAsync(
                    cacheKey,
                    cacheEntry,
                    entryOptions,
                    descriptor.ConsiderUow,
                    cancellationToken
                )
                .ConfigureAwait(false);

            RegisterCacheKey(cacheKey, result, descriptor);

            if (deferred && _storage.GetCurrentUnitOfWork() is IUnitOfWork unitOfWork)
            {
                // Restore the registry entry after post-commit completion in case an
                // invalidation callback in the same UoW cleaned the previous snapshot.
                unitOfWork.OnCompleted(() =>
                {
                    RegisterCacheKey(cacheKey, result, descriptor);
                    return Task.CompletedTask;
                });
            }
        }
        catch (Exception exception)
        {
            _metrics.RecordError(cacheKey, exception);
            _logger.LogWarning(
                exception,
                "Failed to write method cache entry {CacheKey}. Returning the method result.",
                cacheKey
            );

            if (options.ThrowOnError)
            {
                throw;
            }
        }

        return result;
    }

    private void RegisterCacheKey(
        string cacheKey,
        object? result,
        AutoCacheCallDescriptor descriptor
    )
    {
        var entityTypes = descriptor.InvalidateOnEntities;
        if (entityTypes == null || entityTypes.Length == 0)
        {
            return;
        }

        var bucketKey = AutoCacheConstants.AllBucketsKey;
        if (descriptor.Scope == AutoCacheScope.Entity)
        {
            var keys = _options.Value.GetKeyParameters(result);
            var entityKey = AutoCacheKeyHelper.CreateEntityKey(keys);
            if (entityKey != null)
            {
                bucketKey = AutoCacheConstants.EntityKeyBucketPrefix + entityKey;
            }
        }

        var tenantId = _currentTenant.Id;
        foreach (var entityType in entityTypes.Distinct())
        {
            _keyStore.AddCacheKey(entityType, tenantId, bucketKey, cacheKey);
        }
    }

    private string BuildCacheKey<TResult>(
        AutoCacheCallDescriptor descriptor,
        AutoCacheOptions options
    )
    {
        var argumentsJson = _jsonSerializer.Serialize(
            descriptor.Arguments,
            camelCase: false,
            indented: false
        );
        var scopeKey = BuildScopeKey(descriptor.Scope);
        var additionalKey = descriptor.AdditionalCacheKey ?? string.Empty;
        var resultType = typeof(TResult).FullName ?? typeof(TResult).Name;
        var baseKey =
            $"{options.KeyPrefix}{AutoCacheConstants.KeySeparator}{additionalKey}{AutoCacheConstants.KeySeparator}{scopeKey}{AutoCacheConstants.KeySeparator}{descriptor.MethodIdentity}{AutoCacheConstants.KeySeparator}{resultType}{AutoCacheConstants.KeySeparator}{argumentsJson}";

        if (
            !options.EnableKeyCompression
            || baseKey.Length <= options.MaxKeyLengthBeforeCompression
        )
        {
            return baseKey;
        }

        var hash = ComputeSha256(baseKey);
        return $"{options.KeyPrefix}{AutoCacheConstants.KeySeparator}{additionalKey}{AutoCacheConstants.KeySeparator}{scopeKey}{AutoCacheConstants.KeySeparator}{hash}";
    }

    protected virtual string BuildScopeKey(AutoCacheScope scope)
    {
        switch (scope)
        {
            case AutoCacheScope.Global:
                return "g";
            case AutoCacheScope.CurrentUser:
                return "u:"
                    + (_currentUser.Id?.ToString() ?? AutoCacheConstants.Scopes.Anonymous);
            case AutoCacheScope.AuthenticatedUser:
                return "a:"
                    + (
                        _currentUser.IsAuthenticated
                            ? AutoCacheConstants.Scopes.Authenticated
                            : AutoCacheConstants.Scopes.Unauthenticated
                    );
            case AutoCacheScope.Entity:
                return "e";
            default:
                throw new ArgumentOutOfRangeException(nameof(scope), scope, null);
        }
    }

    protected virtual string BuildMethodIdentity(Type callerType, MethodInfo method)
    {
        var parameterTypes = method
            .GetParameters()
            .Select(parameter => parameter.ParameterType.FullName ?? parameter.ParameterType.Name);
        var genericArity = method.IsGenericMethod
            ? method.GetGenericArguments().Length
            : 0;

        return $"{callerType.FullName ?? callerType.Name}.{method.Name}`{genericArity}({string.Join(",", parameterTypes)})";
    }

    protected virtual string BuildManualMethodIdentity(
        Type callerType,
        string methodName,
        object?[] parameters
    )
    {
        var parameterTypes = parameters.Select(parameter =>
            parameter == null
                ? "null"
                : parameter.GetType().FullName ?? parameter.GetType().Name
        );

        return $"{callerType.FullName ?? callerType.Name}.{methodName}({string.Join(",", parameterTypes)})";
    }

    protected virtual object?[] GetArgumentsForKey(
        MethodInfo method,
        MethodInfo declaredMethod,
        Type callerType,
        object?[] arguments
    )
    {
        var parameters = method.GetParameters();
        var values = new List<object?>(parameters.Length);

        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            if (
                parameter.ParameterType == typeof(CancellationToken)
                || AutoCacheAttributeHelper.IsParameterKeyIgnored(
                    method,
                    declaredMethod,
                    callerType,
                    i
                )
            )
            {
                continue;
            }

            values.Add(i < arguments.Length ? arguments[i] : null);
        }

        return values.ToArray();
    }

    protected virtual DistributedCacheEntryOptions CreateOptionsForAttribute(
        CacheAttribute attribute
    )
    {
        var options = _options.Value;
        return new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ResolveExpiration(
                attribute.AbsoluteExpirationRelativeToNow,
                options.DefaultAbsoluteExpirationRelativeToNow
            ),
            SlidingExpiration = ResolveExpiration(
                attribute.SlidingExpiration,
                options.DefaultSlidingExpiration
            )
        };
    }

    protected virtual DistributedCacheEntryOptions CreateDefaultOptions(
        AutoCacheOptions options
    )
    {
        return new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ToTimeSpan(
                options.DefaultAbsoluteExpirationRelativeToNow
            ),
            SlidingExpiration = ToTimeSpan(options.DefaultSlidingExpiration)
        };
    }

    private static TimeSpan? ResolveExpiration(long attributeValue, long defaultValue)
    {
        if (attributeValue < 0)
        {
            return null;
        }

        if (attributeValue > 0)
        {
            return TimeSpan.FromMilliseconds(attributeValue);
        }

        return ToTimeSpan(defaultValue);
    }

    private static TimeSpan? ToTimeSpan(long milliseconds)
    {
        return milliseconds > 0 ? TimeSpan.FromMilliseconds(milliseconds) : (TimeSpan?)null;
    }

    private static string ComputeSha256(string value)
    {
        using (var sha256 = SHA256.Create())
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            var hash = sha256.ComputeHash(bytes);
            var builder = new StringBuilder(hash.Length * 2);
            foreach (var b in hash)
            {
                builder.Append(b.ToString("x2"));
            }

            return builder.ToString();
        }
    }

    private sealed class AutoCacheCallDescriptor
    {
        public string MethodIdentity { get; set; } = string.Empty;

        public object?[] Arguments { get; set; } = Array.Empty<object?>();

        public AutoCacheScope Scope { get; set; }

        public bool ConsiderUow { get; set; }

        public Type[] InvalidateOnEntities { get; set; } = Array.Empty<Type>();

        public string? AdditionalCacheKey { get; set; }
    }
}
