using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Caching;
using System.Web.Hosting;
using Microsoft.Extensions.FileProviders;
using Volo.Abp;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// ASP.NET MVC 5 virtual path provider that exposes embedded Razor views registered in
/// ABP's virtual file system. Physical files take precedence so applications can override
/// module views.
/// </summary>
public class AbpMvcVirtualPathProvider : VirtualPathProvider
{
    protected IVirtualFileProvider VirtualFileProvider { get; }

    protected AbpMvcVirtualFileSystemOptions Options { get; }

    protected VirtualPathProvider? FallbackProvider { get; }

    public AbpMvcVirtualPathProvider(
        IVirtualFileProvider virtualFileProvider,
        AbpMvcVirtualFileSystemOptions options)
        : this(previousProvider: null, virtualFileProvider, options)
    {
    }

    public AbpMvcVirtualPathProvider(
        VirtualPathProvider? previousProvider,
        IVirtualFileProvider virtualFileProvider,
        AbpMvcVirtualFileSystemOptions options)
    {
        FallbackProvider = previousProvider;
        VirtualFileProvider = Check.NotNull(virtualFileProvider, nameof(virtualFileProvider));
        Options = Check.NotNull(options, nameof(options));
    }

    public override bool FileExists(string virtualPath)
    {
        var physical = GetPhysicalProvider();
        return (physical != null && physical.FileExists(virtualPath)) ||
               TryGetVirtualFileInfo(virtualPath, out _);
    }

    public override VirtualFile GetFile(string virtualPath)
    {
        var physical = GetPhysicalProvider();
        if (physical != null && physical.FileExists(virtualPath))
        {
            return physical.GetFile(virtualPath);
        }

        if (TryGetVirtualFileInfo(virtualPath, out var fileInfo))
        {
            return new AbpVirtualFile(virtualPath, fileInfo!);
        }

        if (physical != null)
        {
            return physical.GetFile(virtualPath);
        }

        throw new FileNotFoundException(
            $"The virtual file '{virtualPath}' was not found.",
            virtualPath
        );
    }

    public override bool DirectoryExists(string virtualDir)
    {
        var physical = GetPhysicalProvider();
        if (physical != null && physical.DirectoryExists(virtualDir))
        {
            return true;
        }

        return TryGetVirtualDirectory(virtualDir);
    }

    public override VirtualDirectory GetDirectory(string virtualDir)
    {
        var physical = GetPhysicalProvider();
        if (physical != null && physical.DirectoryExists(virtualDir))
        {
            return physical.GetDirectory(virtualDir);
        }

        if (TryGetVirtualDirectory(virtualDir))
        {
            return new AbpVirtualDirectory(virtualDir);
        }

        if (physical != null)
        {
            return physical.GetDirectory(virtualDir);
        }

        throw new DirectoryNotFoundException(
            $"The virtual directory '{virtualDir}' was not found."
        );
    }

    public override string GetFileHash(
        string virtualPath,
        IEnumerable virtualPathDependencies)
    {
        var physical = GetPhysicalProvider();
        var dependencies = GetDependencyPaths(virtualPathDependencies);
        var hasVirtualDependency = IsVirtualOnlyFile(virtualPath) ||
                                   dependencies.Any(IsVirtualOnlyFile);

        if (!hasVirtualDependency && physical != null)
        {
            return physical.GetFileHash(virtualPath, virtualPathDependencies);
        }

        var builder = new StringBuilder(virtualPath);
        foreach (var dependency in dependencies)
        {
            builder.Append('|').Append(dependency);
            if (TryGetVirtualFileInfo(dependency, out var info))
            {
                builder.Append(':')
                    .Append(info!.LastModified.UtcTicks)
                    .Append(':')
                    .Append(info.Length);
            }
            else if (physical != null && physical.FileExists(dependency))
            {
                try
                {
                    builder.Append(':').Append(
                        physical.GetFileHash(dependency, Array.Empty<string>())
                    );
                }
                catch
                {
                    // Ignore unavailable physical dependency hashes.
                }
            }
        }

        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToBase64String(hash);
    }

    public override CacheDependency? GetCacheDependency(
        string virtualPath,
        IEnumerable virtualPathDependencies,
        DateTime utcStart)
    {
        if (IsVirtualOnlyFile(virtualPath) ||
            GetDependencyPaths(virtualPathDependencies).Any(IsVirtualOnlyFile))
        {
            return null;
        }

        var physical = GetPhysicalProvider();
        return physical != null
            ? physical.GetCacheDependency(virtualPath, virtualPathDependencies, utcStart)
            : null;
    }

    private static List<string> GetDependencyPaths(IEnumerable? virtualPathDependencies)
    {
        var dependencies = new List<string>();
        if (virtualPathDependencies == null)
        {
            return dependencies;
        }

        foreach (var dependency in virtualPathDependencies)
        {
            if (dependency is string path)
            {
                dependencies.Add(path);
            }
        }

        return dependencies;
    }

    protected virtual VirtualPathProvider? GetPhysicalProvider()
    {
        if (FallbackProvider != null)
        {
            return FallbackProvider;
        }

        TryGetFrameworkPreviousProvider(out var previous);
        return previous;
    }

    private bool TryGetFrameworkPreviousProvider(out VirtualPathProvider? previous)
    {
        // VirtualPathProvider.Previous is populated by ASP.NET after registration.
        // Accessing it is only valid once the provider is registered.
        previous = null;
        if (!HostingEnvironment.IsHosted)
        {
            return false;
        }

        try
        {
            previous = Previous;
            return previous != null;
        }
        catch
        {
            return false;
        }
    }

    protected virtual bool IsVirtualOnlyFile(string virtualPath)
    {
        if (!TryGetVirtualFileInfo(virtualPath, out _))
        {
            return false;
        }

        var previous = GetPhysicalProvider();
        return previous == null || !previous.FileExists(virtualPath);
    }

    protected virtual bool TryGetVirtualFileInfo(string virtualPath, out IFileInfo? fileInfo)
    {
        fileInfo = null;
        if (!Options.EnableVirtualViews ||
            !TryGetAppRelativePath(virtualPath, out var appRelativePath) ||
            !Options.IsAllowedVirtualViewPath(appRelativePath))
        {
            return false;
        }

        var info = VirtualFileProvider.GetFileInfo(appRelativePath);
        if (!info.Exists || info.IsDirectory)
        {
            return false;
        }

        fileInfo = info;
        return true;
    }

    protected virtual bool TryGetVirtualDirectory(string virtualDir)
    {
        if (!Options.EnableVirtualViews ||
            !TryGetAppRelativePath(virtualDir, out var appRelativePath))
        {
            return false;
        }

        var folder = "/" + appRelativePath.Trim('/');
        if (!IsUnderAllowedViewFolder(folder))
        {
            return false;
        }

        var contents = VirtualFileProvider.GetDirectoryContents(folder);
        if (contents.Exists)
        {
            return true;
        }

        // A directory can exist implicitly when an embedded file lives below it.
        // GetDirectoryContents on manifest providers returns existing parent folders,
        // but fall through to checking for any child path for custom providers.
        if (TryGetVirtualFileInfo(folder + "/__probe__.cshtml", out _))
        {
            return true;
        }

        return false;
    }

    protected virtual bool IsUnderAllowedViewFolder(string folder)
    {
        foreach (var allowed in Options.ViewFolders)
        {
            if (string.IsNullOrWhiteSpace(allowed))
            {
                continue;
            }

            var normalized = allowed.Replace('\\', '/').Trim();
            if (!normalized.StartsWith("/", StringComparison.Ordinal))
            {
                normalized = "/" + normalized;
            }

            normalized = normalized.TrimEnd('/');
            if (folder.Equals(normalized, StringComparison.OrdinalIgnoreCase) ||
                folder.StartsWith(normalized + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    protected virtual bool TryGetAppRelativePath(string virtualPath, out string appRelativePath)
    {
        appRelativePath = string.Empty;
        if (string.IsNullOrWhiteSpace(virtualPath))
        {
            return false;
        }

        var path = virtualPath.Replace('\\', '/').Trim();
        var queryIndex = path.IndexOfAny(new[] { '?', '#' });
        if (queryIndex >= 0)
        {
            path = path.Substring(0, queryIndex);
        }

        if (path.StartsWith("~/", StringComparison.Ordinal))
        {
            path = path.Substring(1);
        }
        else if (!path.StartsWith("/", StringComparison.Ordinal))
        {
            path = "/" + path;
        }

        if (path.Contains("/../", StringComparison.Ordinal) ||
            path.EndsWith("/..", StringComparison.Ordinal))
        {
            return false;
        }

        appRelativePath = path;
        return true;
    }

    private sealed class AbpVirtualFile : VirtualFile
    {
        private readonly IFileInfo _fileInfo;

        public AbpVirtualFile(string virtualPath, IFileInfo fileInfo)
            : base(virtualPath)
        {
            _fileInfo = fileInfo;
        }

        public override Stream Open()
        {
            return _fileInfo.CreateReadStream();
        }
    }

    private sealed class AbpVirtualDirectory : VirtualDirectory
    {
        public AbpVirtualDirectory(string virtualPath)
            : base(virtualPath)
        {
        }

        public override IEnumerable Directories => Array.Empty<object>();

        public override IEnumerable Files => Array.Empty<object>();

        public override IEnumerable Children => Array.Empty<object>();
    }
}
