using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.AspNet.Cache.Method;

public class AutoCacheOptions
{
    private readonly object _selectorSync = new object();

    private readonly List<KeyParameterSelectorEntry> _keyParameterSelectors =
        new List<KeyParameterSelectorEntry>
        {
            new KeyParameterSelectorEntry(
                int.MaxValue,
                result => result is IEntity entity ? entity.GetKeys() : null
            )
        };

    /// <summary>Default: true.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Default absolute expiration in milliseconds when the attribute does not specify one.
    /// Default: 300000 (5 minutes). A value &lt;= 0 disables the default absolute expiration.
    /// </summary>
    public long DefaultAbsoluteExpirationRelativeToNow { get; set; } = 300000;

    /// <summary>
    /// Default sliding expiration in milliseconds when the attribute does not specify one.
    /// Default: 0 (disabled).
    /// </summary>
    public long DefaultSlidingExpiration { get; set; }

    /// <summary>Enable detailed hit/miss/error logging. Default: false.</summary>
    public bool EnableLogging { get; set; }

    /// <summary>Enable hit/miss/error metrics collection. Default: false.</summary>
    public bool EnableMetrics { get; set; }

    /// <summary>
    /// Throw cache exceptions instead of logging and falling back to method execution.
    /// Method exceptions are never affected by this option. Default: false.
    /// </summary>
    public bool ThrowOnError { get; set; }

    /// <summary>Global prefix for generated cache keys. Default: "AutoCache".</summary>
    public string KeyPrefix { get; set; } = "AutoCache";

    /// <summary>Hash overly long cache keys with SHA-256. Default: true.</summary>
    public bool EnableKeyCompression { get; set; } = true;

    /// <summary>Maximum cache key length before compression is applied. Default: 250.</summary>
    public int MaxKeyLengthBeforeCompression { get; set; } = 250;

    public virtual void AddKeyParametersSelector(
        int order,
        Func<object?, object?[]?> selector
    )
    {
        Check.NotNull(selector, nameof(selector));

        lock (_selectorSync)
        {
            _keyParameterSelectors.Add(new KeyParameterSelectorEntry(order, selector));
        }
    }

    public virtual void AddKeyParametersSelector(Func<object?, object?[]?> selector)
    {
        AddKeyParametersSelector(1000, selector);
    }

    public virtual void AddKeyParametersSelector<T>(
        Func<T, object?[]?> selector,
        int order = 1000
    )
    {
        Check.NotNull(selector, nameof(selector));
        AddKeyParametersSelector(
            order,
            result => result is T typedResult ? selector(typedResult) : null
        );
    }

    public virtual object?[]? GetKeyParameters(object? result)
    {
        if (result == null)
        {
            return null;
        }

        List<KeyParameterSelectorEntry> selectors;
        lock (_selectorSync)
        {
            selectors = _keyParameterSelectors.OrderBy(x => x.Order).ToList();
        }

        foreach (var selector in selectors)
        {
            var keys = selector.Selector(result);
            if (keys != null && keys.Length > 0)
            {
                return keys;
            }
        }

        return null;
    }

    private sealed class KeyParameterSelectorEntry
    {
        public int Order { get; }

        public Func<object?, object?[]?> Selector { get; }

        public KeyParameterSelectorEntry(int order, Func<object?, object?[]?> selector)
        {
            Order = order;
            Selector = selector;
        }
    }
}
