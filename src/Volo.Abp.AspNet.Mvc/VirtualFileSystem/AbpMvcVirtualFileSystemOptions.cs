using System;
using System.Collections.Generic;
using System.Web;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// Options for serving views and static UI assets from ABP's virtual file system
/// (embedded resources in module assemblies) in an ASP.NET MVC 5 application.
/// </summary>
public class AbpMvcVirtualFileSystemOptions
{
    public bool EnableVirtualViews { get; set; } = true;

    public bool EnableVirtualStaticFiles { get; set; } = true;

    public List<string> ViewFolders { get; }

    public List<string> StaticFileFolders { get; }

    public HashSet<string> StaticFileExtensions { get; }

    public Dictionary<string, string> ContentTypeMaps { get; }

    public TimeSpan StaticFileCacheMaxAge { get; set; } = TimeSpan.FromDays(365);

    public AbpMvcVirtualFileSystemOptions()
    {
        ViewFolders = new List<string>
        {
            "/Views",
            "/Themes",
            "/Pages",
            "/Components"
        };

        StaticFileFolders = new List<string>
        {
            "/Views",
            "/Themes",
            "/Pages",
            "/Components",
            "/Content",
            "/client-scripts"
        };

        StaticFileExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".css",
            ".js",
            ".mjs",
            ".map",
            ".json",
            ".svg",
            ".png",
            ".jpg",
            ".jpeg",
            ".gif",
            ".webp",
            ".ico",
            ".woff",
            ".woff2",
            ".ttf",
            ".eot",
            ".otf",
            ".txt",
            ".md",
            ".xml",
            ".html",
            ".htm",
            ".wasm"
        };

        ContentTypeMaps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".css"] = "text/css; charset=utf-8",
            [".js"] = "application/javascript; charset=utf-8",
            [".mjs"] = "application/javascript; charset=utf-8",
            [".map"] = "application/json; charset=utf-8",
            [".json"] = "application/json; charset=utf-8",
            [".svg"] = "image/svg+xml",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".gif"] = "image/gif",
            [".webp"] = "image/webp",
            [".ico"] = "image/x-icon",
            [".woff"] = "font/woff",
            [".woff2"] = "font/woff2",
            [".ttf"] = "font/ttf",
            [".eot"] = "application/vnd.ms-fontobject",
            [".otf"] = "font/otf",
            [".txt"] = "text/plain; charset=utf-8",
            [".md"] = "text/markdown; charset=utf-8",
            [".xml"] = "text/xml; charset=utf-8",
            [".html"] = "text/html; charset=utf-8",
            [".htm"] = "text/html; charset=utf-8",
            [".wasm"] = "application/wasm"
        };
    }

    public virtual bool IsAllowedVirtualViewPath(string appRelativePath)
    {
        return IsAllowedFilePath(appRelativePath, ViewFolders, new[] { ".cshtml", ".vbhtml" });
    }

    public virtual bool IsAllowedStaticFilePath(string appRelativePath)
    {
        return IsAllowedFilePath(appRelativePath, StaticFileFolders, StaticFileExtensions);
    }

    public virtual bool IsAllowedStaticFileExtension(string appRelativePath)
    {
        return IsAllowedExtension(appRelativePath, StaticFileExtensions);
    }

    protected virtual bool IsAllowedExtension(
        string appRelativePath,
        IEnumerable<string> extensions)
    {
        if (string.IsNullOrWhiteSpace(appRelativePath))
        {
            return false;
        }

        var normalized = appRelativePath.Replace('\\', '/').Trim();
        if (!normalized.StartsWith("/", StringComparison.Ordinal))
        {
            normalized = "/" + normalized;
        }

        foreach (var extension in extensions)
        {
            if (normalized.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public virtual string GetContentType(string path)
    {
        var extension = System.IO.Path.GetExtension(path);
        if (!string.IsNullOrEmpty(extension) &&
            ContentTypeMaps.TryGetValue(extension, out var contentType))
        {
            return contentType;
        }

        if (!string.IsNullOrEmpty(extension))
        {
            try
            {
                return MimeMapping.GetMimeMapping(path);
            }
            catch
            {
                // Fall through to the default content type.
            }
        }

        return "application/octet-stream";
    }

    protected virtual bool IsAllowedFilePath(
        string appRelativePath,
        IEnumerable<string> folders,
        IEnumerable<string> extensions)
    {
        if (string.IsNullOrWhiteSpace(appRelativePath))
        {
            return false;
        }

        var normalized = appRelativePath.Replace('\\', '/').Trim();
        if (!normalized.StartsWith("/", StringComparison.Ordinal))
        {
            normalized = "/" + normalized;
        }

        if (normalized.Contains("/../", StringComparison.Ordinal) ||
            normalized.EndsWith("/..", StringComparison.Ordinal))
        {
            return false;
        }

        if (!IsAllowedExtension(normalized, extensions))
        {
            return false;
        }

        foreach (var folder in folders)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                continue;
            }

            var normalizedFolder = folder.Replace('\\', '/').Trim();
            if (!normalizedFolder.StartsWith("/", StringComparison.Ordinal))
            {
                normalizedFolder = "/" + normalizedFolder;
            }

            normalizedFolder = normalizedFolder.TrimEnd('/');
            if (normalized.Equals(normalizedFolder, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (normalized.StartsWith(normalizedFolder + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
