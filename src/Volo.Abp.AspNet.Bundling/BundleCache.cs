using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Volo.Abp.AspNet.Bundling;

public class BundleCacheItem
{
    public List<BundleFile> Files { get; }

    public List<IDisposable> WatchDisposeHandles { get; }

    public BundleCacheItem(List<BundleFile> files)
    {
        Files = files;
        WatchDisposeHandles = new List<IDisposable>();
    }
}

public interface IBundleCache
{
    BundleCacheItem GetOrAdd(string bundleName, Func<BundleCacheItem> factory);

    bool Remove(string bundleName);
}

public class BundleCache : IBundleCache
{
    private readonly ConcurrentDictionary<string, BundleCacheItem> _cache =
        new ConcurrentDictionary<string, BundleCacheItem>(StringComparer.OrdinalIgnoreCase);

    public BundleCacheItem GetOrAdd(string bundleName, Func<BundleCacheItem> factory)
    {
        return _cache.GetOrAdd(bundleName, _ => factory());
    }

    public bool Remove(string bundleName)
    {
        return _cache.TryRemove(bundleName, out _);
    }
}
