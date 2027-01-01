using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Bundling;

/// <summary>
/// Tracks bundle resources already rendered for the current HTTP request so the same
/// style/script is not emitted twice when multiple bundles or widgets share it.
/// </summary>
public interface IWebRequestResources
{
    List<BundleFile> TryAdd(List<BundleFile> resources);
}

public class WebRequestResources : IWebRequestResources
{
    protected Dictionary<string, List<BundleFile>> Resources { get; } =
        new Dictionary<string, List<BundleFile>>(StringComparer.OrdinalIgnoreCase);

    protected IOwinContextAccessor OwinContextAccessor { get; }

    public WebRequestResources(IOwinContextAccessor owinContextAccessor)
    {
        OwinContextAccessor = owinContextAccessor;
    }

    public virtual List<BundleFile> TryAdd(List<BundleFile> resources)
    {
        if (resources == null || resources.Count == 0)
        {
            return new List<BundleFile>();
        }

        var path = GetRequestPath();
        if (path == null)
        {
            // No active HTTP request (for example bundling unit tests); do not deduplicate.
            return resources.ToList();
        }

        if (Resources.TryGetValue(path, out var existing))
        {
            var resourcesToBeAdded = resources.Except(existing).ToList();
            existing.AddRange(resourcesToBeAdded);
            return resourcesToBeAdded;
        }

        Resources.Add(path, resources);
        return resources.ToList();
    }

    protected virtual string? GetRequestPath()
    {
        var path = OwinContextAccessor.Context?.Request?.Path.Value;
        if (!string.IsNullOrEmpty(path))
        {
            return path;
        }

        var current = HttpContext.Current?.Request?.Path;
        return string.IsNullOrEmpty(current) ? null : current;
    }
}
