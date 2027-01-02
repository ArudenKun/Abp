using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.DynamicProxy;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheInterceptor : AbpInterceptor, ITransientDependency
{
    private static readonly ConcurrentDictionary<Type, MethodInfo> InterceptMethods =
        new ConcurrentDictionary<Type, MethodInfo>();

    private readonly AutoCacheManager _autoCacheManager;
    private readonly IOptions<AutoCacheOptions> _options;
    private readonly ILogger<AutoCacheInterceptor> _logger;

    public AutoCacheInterceptor(
        AutoCacheManager autoCacheManager,
        IOptions<AutoCacheOptions> options,
        ILogger<AutoCacheInterceptor> logger
    )
    {
        _autoCacheManager = Check.NotNull(autoCacheManager, nameof(autoCacheManager));
        _options = Check.NotNull(options, nameof(options));
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public override async Task InterceptAsync(IAbpMethodInvocation invocation)
    {
        if (!_options.Value.Enabled)
        {
            await invocation.ProceedAsync().ConfigureAwait(false);
            return;
        }

        var attribute = AutoCacheAttributeHelper.GetCacheAttribute(
            invocation.Method,
            invocation.TargetObject
        );
        if (attribute == null)
        {
            await invocation.ProceedAsync().ConfigureAwait(false);
            return;
        }

        if (!TryGetResultType(invocation.Method.ReturnType, out var resultType))
        {
            _logger.LogDebug(
                "Method {MethodName} is marked with [Cache] but its return type {ReturnType} is not cacheable; executing without caching.",
                invocation.Method.Name,
                invocation.Method.ReturnType.FullName
            );
            await invocation.ProceedAsync().ConfigureAwait(false);
            return;
        }

        try
        {
            var interceptMethod = InterceptMethods.GetOrAdd(
                resultType,
                type =>
                    typeof(AutoCacheInterceptor)
                        .GetMethod(
                            nameof(InterceptWithResultAsync),
                            BindingFlags.NonPublic | BindingFlags.Instance
                        )!
                        .MakeGenericMethod(type)
            );

            var task = (Task)interceptMethod.Invoke(this, new object[] { invocation, attribute })!;
            await task.ConfigureAwait(false);

            if (IsSynchronousReturnType(invocation.Method.ReturnType))
            {
                TrySetSynchronousReturnValue(invocation, invocation.ReturnValue);
            }
        }
        catch (TargetInvocationException exception) when (exception.InnerException != null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private async Task InterceptWithResultAsync<TResult>(
        IAbpMethodInvocation invocation,
        CacheAttribute attribute
    )
    {
        var targetType = invocation.TargetObject != null
            ? ProxyHelper.GetUnProxiedType(invocation.TargetObject)
            : invocation.Method.DeclaringType;

        if (targetType == null)
        {
            await invocation.ProceedAsync().ConfigureAwait(false);
            return;
        }

        var resolvedMethod = AutoCacheAttributeHelper.ResolveMethod(
            invocation.Method,
            targetType
        );
        var result = await _autoCacheManager
            .GetOrAddForInvocationAsync(
                resolvedMethod,
                invocation.Method,
                targetType,
                invocation.Arguments,
                attribute,
                async () =>
                {
                    await invocation.ProceedAsync().ConfigureAwait(false);
                    return (TResult)invocation.ReturnValue!;
                }
            )
            .ConfigureAwait(false);

        invocation.ReturnValue = result!;
    }

    private static bool IsSynchronousReturnType(Type returnType)
    {
        return !(
            returnType.IsGenericType
            && returnType.GetGenericTypeDefinition() == typeof(Task<>)
        );
    }

    private void TrySetSynchronousReturnValue(
        IAbpMethodInvocation invocation,
        object? result
    )
    {
        // ABP's Castle sync interceptor adapter discards the interceptor's task
        // result, so a cache hit must also update the underlying Castle invocation
        // to propagate the cached value for synchronous methods.
        try
        {
            var invocationProperty = invocation
                .GetType()
                .GetProperty(
                    "Invocation",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public
                );
            var innerInvocation = invocationProperty?.GetValue(invocation);
            if (innerInvocation == null)
            {
                return;
            }

            var returnValueProperty = innerInvocation
                .GetType()
                .GetProperty(
                    "ReturnValue",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                );
            if (returnValueProperty == null || !returnValueProperty.CanWrite)
            {
                return;
            }

            returnValueProperty.SetValue(innerInvocation, result);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Failed to propagate the cached result to the synchronous Castle invocation for method {MethodName}.",
                invocation.Method.Name
            );
        }
    }

    private static bool TryGetResultType(Type returnType, out Type resultType)
    {
        resultType = typeof(void);

        if (returnType == null || returnType == typeof(void) || returnType == typeof(Task))
        {
            return false;
        }

        if (returnType.IsByRef || returnType.IsPointer)
        {
            return false;
        }

        if (returnType.IsGenericType)
        {
            var definition = returnType.GetGenericTypeDefinition();
            if (definition == typeof(Task<>))
            {
                resultType = returnType.GetGenericArguments()[0];
                return true;
            }

            if (
                string.Equals(
                    definition.FullName,
                    "System.Threading.Tasks.ValueTask`1",
                    StringComparison.Ordinal
                )
            )
            {
                return false;
            }
        }

        if (typeof(Task).IsAssignableFrom(returnType))
        {
            return false;
        }

        if (
            string.Equals(
                returnType.FullName,
                "System.Threading.Tasks.ValueTask",
                StringComparison.Ordinal
            )
        )
        {
            return false;
        }

        resultType = returnType;
        return true;
    }
}
