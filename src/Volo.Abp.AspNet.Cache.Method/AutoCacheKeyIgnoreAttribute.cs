using System;

namespace Volo.Abp.AspNet.Cache.Method;

/// <summary>
/// Excludes a method parameter from method cache key generation.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = true)]
public class AutoCacheKeyIgnoreAttribute : Attribute
{
}
