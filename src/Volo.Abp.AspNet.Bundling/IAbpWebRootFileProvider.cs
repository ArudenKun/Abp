using System;
using System.IO;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Volo.Abp.AspNet.Bundling;

public interface IAbpWebRootFileProvider : IFileProvider
{
    string RootPath { get; }
}

/// <summary>
/// Resolves web-root relative paths (including "~/..." and "/...") from the ASP.NET web root.
/// </summary>
public class AbpWebRootFileProvider : IAbpWebRootFileProvider
{
    private readonly PhysicalFileProvider _provider;

    public string RootPath { get; }

    public AbpWebRootFileProvider()
        : this(null)
    {
    }

    public AbpWebRootFileProvider(string? rootPath)
    {
        var resolved = rootPath;
        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = System.Web.Hosting.HostingEnvironment.MapPath("~/");
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath;
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = AppDomain.CurrentDomain.BaseDirectory;
        }

        RootPath = Path.GetFullPath(resolved!).TrimEnd('\\', '/');
        Directory.CreateDirectory(RootPath);
        _provider = new PhysicalFileProvider(RootPath);
    }

    public IFileInfo GetFileInfo(string subpath)
    {
        return _provider.GetFileInfo(NormalizePath(subpath));
    }

    public IDirectoryContents GetDirectoryContents(string subpath)
    {
        return _provider.GetDirectoryContents(NormalizePath(subpath));
    }

    public IChangeToken Watch(string filter)
    {
        return _provider.Watch(NormalizePath(filter));
    }

    public static string NormalizePath(string? path)
    {
        var normalized = (path ?? string.Empty).Replace('\\', '/').Trim();
        if (normalized.StartsWith("~/", StringComparison.Ordinal))
        {
            normalized = normalized.Substring(2);
        }
        else if (normalized.StartsWith("~", StringComparison.Ordinal))
        {
            normalized = normalized.Substring(1);
        }

        return normalized.TrimStart('/');
    }
}
