using System;
using System.Collections.Concurrent;

namespace Volo.Abp.AspNet.Bundling;

public interface IBundleStore
{
    bool TryGet(string path, out string? content);

    void Set(string path, string content);

    bool Remove(string path);
}

/// <summary>
/// In-memory store for generated bundle contents, served by the bundling middleware.
/// </summary>
public class BundleStore : IBundleStore
{
    private readonly ConcurrentDictionary<string, string> _contents =
        new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public bool TryGet(string path, out string? content)
    {
        return _contents.TryGetValue(NormalizePath(path), out content);
    }

    public void Set(string path, string content)
    {
        _contents[NormalizePath(path)] = content;
    }

    public bool Remove(string path)
    {
        return _contents.TryRemove(NormalizePath(path), out _);
    }

    public static string NormalizePath(string path)
    {
        return "/" + (path ?? string.Empty).Replace('\\', '/').TrimStart('/');
    }
}
