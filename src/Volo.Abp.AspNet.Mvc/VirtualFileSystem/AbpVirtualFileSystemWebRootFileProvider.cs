using System;
using System.Collections.Generic;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// Composes the physical ASP.NET Core-style web root (<c>wwwroot</c>) with ABP's
/// <see cref="IVirtualFileProvider"/> so bundling, bundle contributors and static file helpers
/// can read physical and module-embedded UI assets. Physical files take precedence over
/// embedded files. Module assets are embedded under <c>/wwwroot/...</c> and exposed at root URLs.
/// </summary>
public class AbpVirtualFileSystemWebRootFileProvider : IAbpWebRootFileProvider
{
    protected PhysicalFileProvider ApplicationFileProvider { get; }

    protected AbpWebRootFileProvider PhysicalFileProvider { get; }

    protected IVirtualFileProvider VirtualFileProvider { get; }

    protected AbpMvcVirtualFileSystemOptions Options { get; }

    public string RootPath => PhysicalFileProvider.RootPath;

    public string ApplicationRootPath => PhysicalFileProvider.ApplicationRootPath;

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider)
        : this(
            virtualFileProvider,
            new AbpWebRootOptions(),
            new AbpMvcVirtualFileSystemOptions()
        )
    {
    }

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider,
        string? rootPath)
        : this(
            virtualFileProvider,
            new AbpWebRootFileProvider(rootPath),
            new AbpMvcVirtualFileSystemOptions()
        )
    {
    }

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider,
        AbpWebRootOptions webRootOptions,
        AbpMvcVirtualFileSystemOptions? mvcOptions = null)
        : this(
            virtualFileProvider,
            new AbpWebRootFileProvider(webRootOptions),
            mvcOptions
        )
    {
    }

    public AbpVirtualFileSystemWebRootFileProvider(
        IVirtualFileProvider virtualFileProvider,
        AbpWebRootFileProvider physicalFileProvider,
        AbpMvcVirtualFileSystemOptions? mvcOptions = null)
    {
        VirtualFileProvider = Check.NotNull(virtualFileProvider, nameof(virtualFileProvider));
        PhysicalFileProvider = Check.NotNull(
            physicalFileProvider,
            nameof(physicalFileProvider)
        );
        Options = mvcOptions ?? new AbpMvcVirtualFileSystemOptions();
        ApplicationFileProvider = new PhysicalFileProvider(PhysicalFileProvider.ApplicationRootPath);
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

        var wwwrootVirtual = VirtualFileProvider.GetFileInfo("/wwwroot/" + normalized);
        if (wwwrootVirtual.Exists && !wwwrootVirtual.IsDirectory)
        {
            return wwwrootVirtual;
        }

        if (IsFallbackFolder(normalized))
        {
            var appPhysical = ApplicationFileProvider.GetFileInfo(normalized);
            if (appPhysical.Exists)
            {
                return appPhysical;
            }

            var direct = VirtualFileProvider.GetFileInfo("/" + normalized);
            if (direct.Exists && !direct.IsDirectory)
            {
                return direct;
            }
        }

        return new NotFoundFileInfo(normalized);
    }

    public virtual IDirectoryContents GetDirectoryContents(string subpath)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(subpath);
        if (string.IsNullOrEmpty(normalized))
        {
            return PhysicalFileProvider.GetDirectoryContents(string.Empty);
        }

        var physicalContents = PhysicalFileProvider.GetDirectoryContents(normalized);
        if (physicalContents.Exists)
        {
            return physicalContents;
        }

        var virtualContents = VirtualFileProvider.GetDirectoryContents("/wwwroot/" + normalized);
        if (virtualContents.Exists)
        {
            return virtualContents;
        }

        if (IsFallbackFolder(normalized))
        {
            var appPhysicalContents = ApplicationFileProvider.GetDirectoryContents(normalized);
            if (appPhysicalContents.Exists)
            {
                return appPhysicalContents;
            }

            var directContents = VirtualFileProvider.GetDirectoryContents("/" + normalized);
            if (directContents.Exists)
            {
                return directContents;
            }
        }

        return NotFoundDirectoryContents.Singleton;
    }

    public virtual IChangeToken Watch(string filter)
    {
        var normalized = AbpWebRootFileProvider.NormalizePath(filter);
        var tokens = new List<IChangeToken>
        {
            PhysicalFileProvider.Watch(normalized),
            VirtualFileProvider.Watch("/wwwroot/" + normalized)
        };

        if (IsFallbackFolder(normalized))
        {
            tokens.Add(ApplicationFileProvider.Watch(normalized));
            tokens.Add(VirtualFileProvider.Watch("/" + normalized));
        }

        return new CompositeChangeToken(tokens);
    }

    protected virtual bool IsFallbackFolder(string normalizedPath)
    {
        return Options.IsAllowedStaticFilePath("/" + normalizedPath);
    }
}
