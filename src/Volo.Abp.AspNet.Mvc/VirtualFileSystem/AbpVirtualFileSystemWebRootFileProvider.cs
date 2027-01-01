using System;
using System.Collections.Generic;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// Composes the physical web root with ABP's <see cref="IVirtualFileProvider"/> so bundling,
/// bundle contributors and static file helpers can read module-embedded UI assets.
/// Physical files take precedence over virtual files.
/// </summary>
public class AbpVirtualFileSystemWebRootFileProvider : IAbpWebRootFileProvider
{
    protected IAbpWebRootFileProvider PhysicalFileProvider { get; }

    protected IVirtualFileProvider VirtualFileProvider { get; }

    public string RootPath => PhysicalFileProvider.RootPath;

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider)
        : this(virtualFileProvider, rootPath: null)
    {
    }

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider,
        string? rootPath)
    {
        VirtualFileProvider = Check.NotNull(virtualFileProvider, nameof(virtualFileProvider));
        PhysicalFileProvider = new AbpWebRootFileProvider(rootPath);
    }

    public virtual IFileInfo GetFileInfo(string subpath)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(subpath);
        if (string.IsNullOrEmpty(normalized))
        {
            return new NotFoundFileInfo(subpath);
        }

        var physicalFile = PhysicalFileProvider.GetFileInfo(normalized);
        if (physicalFile.Exists)
        {
            return physicalFile;
        }

        return GetVirtualFileInfo(normalized) ?? new NotFoundFileInfo(normalized);
    }

    public virtual IDirectoryContents GetDirectoryContents(string subpath)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(subpath);
        if (string.IsNullOrEmpty(normalized))
        {
            return VirtualFileProvider.GetDirectoryContents("/");
        }

        var physicalContents = PhysicalFileProvider.GetDirectoryContents(normalized);
        if (physicalContents.Exists)
        {
            return physicalContents;
        }

        var virtualContents = VirtualFileProvider.GetDirectoryContents("/" + normalized);
        if (virtualContents.Exists)
        {
            return virtualContents;
        }

        return VirtualFileProvider.GetDirectoryContents("/wwwroot/" + normalized);
    }

    public virtual IChangeToken Watch(string filter)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(filter);
        var tokens = new List<IChangeToken>
        {
            PhysicalFileProvider.Watch(normalized),
            VirtualFileProvider.Watch("/" + normalized),
            VirtualFileProvider.Watch("/wwwroot/" + normalized)
        };

        return new CompositeChangeToken(tokens);
    }

    protected virtual IFileInfo? GetVirtualFileInfo(string normalizedPath)
    {
        var direct = VirtualFileProvider.GetFileInfo("/" + normalizedPath);
        if (direct.Exists && !direct.IsDirectory)
        {
            return direct;
        }

        var wwwroot = VirtualFileProvider.GetFileInfo("/wwwroot/" + normalizedPath);
        if (wwwroot.Exists && !wwwroot.IsDirectory)
        {
            return wwwroot;
        }

        return null;
    }
}
