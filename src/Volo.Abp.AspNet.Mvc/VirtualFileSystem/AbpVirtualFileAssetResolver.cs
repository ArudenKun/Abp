using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.VirtualFileSystem;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

public class AbpVirtualFileAsset
{
    public string RequestPath { get; }

    public string ContentType { get; }

    public byte[] Content { get; }

    public string ETag { get; }

    public DateTimeOffset LastModified { get; }

    public AbpVirtualFileAsset(
        string requestPath,
        string contentType,
        byte[] content,
        string etag,
        DateTimeOffset lastModified)
    {
        RequestPath = requestPath;
        ContentType = contentType;
        Content = content;
        ETag = etag;
        LastModified = lastModified;
    }
}

/// <summary>
/// Resolves physical web-root (<c>wwwroot</c>) or module-embedded (<c>/wwwroot/...</c>)
/// static UI assets for a root-relative request path, mirroring ASP.NET Core web-root behavior.
/// </summary>
public class AbpVirtualFileAssetResolver
{
    protected IVirtualFileProvider VirtualFileProvider { get; }

    protected IAbpWebRootFileProvider WebRootFileProvider { get; }

    protected AbpMvcVirtualFileSystemOptions Options { get; }

    public AbpVirtualFileAssetResolver(
        IVirtualFileProvider virtualFileProvider,
        IAbpWebRootFileProvider webRootFileProvider,
        IOptions<AbpMvcVirtualFileSystemOptions> options)
    {
        VirtualFileProvider = Check.NotNull(virtualFileProvider, nameof(virtualFileProvider));
        WebRootFileProvider = Check.NotNull(webRootFileProvider, nameof(webRootFileProvider));
        Options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual bool TryGetAsset(
        string? requestPath,
        bool includePhysicalFiles,
        out AbpVirtualFileAsset? asset)
    {
        asset = null;
        if (!Options.EnableVirtualStaticFiles ||
            !TryNormalizeRequestPath(requestPath, out var normalizedPath))
        {
            return false;
        }

        var isAllowedFolder = Options.IsAllowedStaticFilePath(normalizedPath);
        var isAllowedExtension = Options.IsAllowedStaticFileExtension(normalizedPath);
        if (!isAllowedFolder && !isAllowedExtension)
        {
            return false;
        }

        if (includePhysicalFiles)
        {
            if (isAllowedExtension)
            {
                var webRootPhysicalPath = Path.Combine(
                    WebRootFileProvider.RootPath,
                    normalizedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)
                );

                if (File.Exists(webRootPhysicalPath))
                {
                    asset = CreatePhysicalAsset(normalizedPath, webRootPhysicalPath);
                    return true;
                }
            }

            if (isAllowedFolder)
            {
                var applicationRootPath = ResolveApplicationRootPath();
                var applicationPhysicalPath = Path.Combine(
                    applicationRootPath,
                    normalizedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)
                );

                if (File.Exists(applicationPhysicalPath))
                {
                    asset = CreatePhysicalAsset(normalizedPath, applicationPhysicalPath);
                    return true;
                }
            }
        }

        var fileInfo = GetVirtualFileInfo(normalizedPath, isAllowedFolder);
        if (fileInfo == null)
        {
            return false;
        }

        using var stream = fileInfo.CreateReadStream();
        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);

        asset = CreateAsset(
            normalizedPath,
            memoryStream.ToArray(),
            fileInfo.LastModified
        );
        return true;
    }

    protected virtual IFileInfo? GetVirtualFileInfo(
        string normalizedPath,
        bool isAllowedFolder)
    {
        var wwwroot = GetWwwRootVirtualFileInfo(normalizedPath.TrimStart('/'));
        if (wwwroot != null)
        {
            return wwwroot;
        }

        if (!isAllowedFolder)
        {
            return null;
        }

        var direct = VirtualFileProvider.GetFileInfo(normalizedPath);
        if (direct.Exists && !direct.IsDirectory)
        {
            return direct;
        }

        return null;
    }

    protected virtual IFileInfo? GetWwwRootVirtualFileInfo(string normalizedPath)
    {
        var wwwroot = VirtualFileProvider.GetFileInfo("/wwwroot/" + normalizedPath);
        if (wwwroot.Exists && !wwwroot.IsDirectory)
        {
            return wwwroot;
        }

        return null;
    }

    protected virtual AbpVirtualFileAsset CreatePhysicalAsset(
        string normalizedPath,
        string physicalPath)
    {
        var physicalInfo = new FileInfo(physicalPath);
        var physicalBytes = File.ReadAllBytes(physicalPath);
        return CreateAsset(
            normalizedPath,
            physicalBytes,
            new DateTimeOffset(physicalInfo.LastWriteTimeUtc, TimeSpan.Zero)
        );
    }

    protected virtual string ResolveApplicationRootPath()
    {
        if (WebRootFileProvider is AbpVirtualFileSystemWebRootFileProvider virtualFileSystemProvider)
        {
            return virtualFileSystemProvider.ApplicationRootPath;
        }

        return AbpWebRootFileProvider.ResolveApplicationRootPath();
    }

    protected virtual AbpVirtualFileAsset CreateAsset(
        string normalizedPath,
        byte[] content,
        DateTimeOffset lastModified)
    {
        using var sha1 = SHA1.Create();
        var hash = sha1.ComputeHash(content);
        var etag = "\"" + BitConverter.ToString(hash).Replace("-", string.Empty) + "\"";

        return new AbpVirtualFileAsset(
            normalizedPath,
            Options.GetContentType(normalizedPath),
            content,
            etag,
            lastModified
        );
    }

    protected virtual bool TryNormalizeRequestPath(
        string? requestPath,
        out string normalizedPath)
    {
        normalizedPath = string.Empty;
        if (string.IsNullOrWhiteSpace(requestPath))
        {
            return false;
        }

        var path = requestPath!;
        var queryIndex = path.IndexOfAny(new[] { '?', '#' });
        if (queryIndex >= 0)
        {
            path = path.Substring(0, queryIndex);
        }

        try
        {
            path = Uri.UnescapeDataString(path);
        }
        catch
        {
            return false;
        }

        path = path.Replace('\\', '/');
        if (path.Contains("\0", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = path.Split('/');
        foreach (var segment in segments)
        {
            if (segment == ".." || segment == ".")
            {
                return false;
            }
        }

        path = "/" + path.Trim('/');
        if (path == "/" || path.EndsWith("/", StringComparison.Ordinal))
        {
            return false;
        }

        normalizedPath = path;
        return true;
    }
}
