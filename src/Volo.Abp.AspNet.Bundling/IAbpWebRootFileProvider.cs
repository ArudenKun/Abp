using System;
using System.IO;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Volo.Abp.AspNet.Bundling;

public interface IAbpWebRootFileProvider : IFileProvider
{
    string RootPath { get; }
}

/// <summary>
/// Resolves web-root relative paths (including "~/..." and "/...") from the application's
/// physical web root. The web root defaults to <c>wwwroot</c>, matching ASP.NET Core.
/// </summary>
public class AbpWebRootFileProvider : IAbpWebRootFileProvider
{
    private readonly PhysicalFileProvider _provider;

    public string RootPath { get; }

    public string ApplicationRootPath { get; }

    public AbpWebRootFileProvider()
        : this(new AbpWebRootOptions())
    {
    }

    public AbpWebRootFileProvider(IOptions<AbpWebRootOptions> options)
        : this(options?.Value ?? new AbpWebRootOptions())
    {
    }

    public AbpWebRootFileProvider(AbpWebRootOptions options)
        : this(ResolveApplicationRootPath(), options ?? new AbpWebRootOptions())
    {
    }

    public AbpWebRootFileProvider(string? applicationRootPath, AbpWebRootOptions options)
        : this(
            ResolveWebRootPath(applicationRootPath, options),
            applicationRootPath
        )
    {
    }

    /// <summary>
    /// Creates a provider for an explicit physical web root path.
    /// </summary>
    public AbpWebRootFileProvider(string? rootPath, string? applicationRootPath = null)
    {
        ApplicationRootPath = string.IsNullOrWhiteSpace(applicationRootPath)
            ? ResolveApplicationRootPath()
            : Path.GetFullPath(applicationRootPath!).TrimEnd('\\', '/');

        var resolvedRoot = string.IsNullOrWhiteSpace(rootPath)
            ? ResolveWebRootPath(ApplicationRootPath, new AbpWebRootOptions())
            : Path.GetFullPath(rootPath!);

        RootPath = resolvedRoot.TrimEnd('\\', '/');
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

    public static string ResolveWebRootPath(
        string? applicationRootPath,
        AbpWebRootOptions? options)
    {
        var appRoot = string.IsNullOrWhiteSpace(applicationRootPath)
            ? ResolveApplicationRootPath()
            : Path.GetFullPath(applicationRootPath!).TrimEnd('\\', '/');

        var configured = options?.WebRootPath;
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = "wwwroot";
        }

        if (Path.IsPathRooted(configured))
        {
            return Path.GetFullPath(configured!);
        }

        return Path.GetFullPath(
            Path.Combine(
                appRoot,
                configured!.Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar)
            )
        );
    }

    public static string ResolveApplicationRootPath()
    {
        var resolved = string.Empty;
        try
        {
            resolved = System.Web.Hosting.HostingEnvironment.MapPath("~/") ?? string.Empty;
        }
        catch
        {
            // HostingEnvironment may be unavailable in some test hosts.
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(resolved))
        {
            resolved = AppDomain.CurrentDomain.BaseDirectory;
        }

        return Path.GetFullPath(resolved!).TrimEnd('\\', '/');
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
