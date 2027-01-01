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
/// Resolves physical or module-embedded static UI assets for a request path.
/// Embedded assets are read through ABP's <see cref="IVirtualFileProvider"/>.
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
        if (!isAllowedFolder && !Options.IsAllowedStaticFileExtension(normalizedPath))
        {
            return false;
        }

        var physicalPath = Path.Combine(
            WebRootFileProvider.RootPath,
            normalizedPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)
        );

        if (isAllowedFolder && File.Exists(physicalPath))
        {
            if (!includePhysicalFiles)
            {
                return false;
            }

            var physicalInfo = new FileInfo(physicalPath);
            var physicalBytes = File.ReadAllBytes(physicalPath);
            asset = CreateAsset(
                normalizedPath,
                physicalBytes,
                new DateTimeOffset(physicalInfo.LastWriteTimeUtc, TimeSpan.Zero)
            );
            return true;
        }

        var fileInfo = isAllowedFolder
            ? GetVirtualFileInfo(normalizedPath.TrimStart('/'))
            : GetWwwRootVirtualFileInfo(normalizedPath.TrimStart('/'));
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

    protected virtual IFileInfo? GetVirtualFileInfo(string normalizedPath)
    {
        var direct = VirtualFileProvider.GetFileInfo("/" + normalizedPath);
        if (direct.Exists && !direct.IsDirectory)
        {
            return direct;
        }

        return GetWwwRootVirtualFileInfo(normalizedPath);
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
