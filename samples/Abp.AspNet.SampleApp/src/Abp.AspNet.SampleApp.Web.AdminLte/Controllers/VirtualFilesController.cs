using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.FileProviders;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.VirtualFileSystem;

namespace Abp.AspNet.SampleApp.Controllers;

public class VirtualFileItemModel
{
    public string Path { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long Length { get; set; }

    public DateTimeOffset LastModified { get; set; }

    public string ContentType { get; set; } = "application/octet-stream";
}

public class VirtualFilesPageModel
{
    public IReadOnlyList<VirtualFileItemModel> Files { get; set; } =
        Array.Empty<VirtualFileItemModel>();

    public string? PreviewPath { get; set; }

    public string? PreviewContent { get; set; }
}

[AbpMvcAuthorize(SampleAppPermissions.Books.Default)]
public class VirtualFilesController : AbpController
{
    private readonly IVirtualFileProvider _virtualFileProvider;

    public VirtualFilesController(IVirtualFileProvider virtualFileProvider)
    {
        _virtualFileProvider = virtualFileProvider;
    }

    [HttpGet]
    public virtual ActionResult Index()
    {
        var files = new List<VirtualFileItemModel>();
        CollectFiles("/VirtualFiles", files);

        var orderedFiles = files.OrderBy(file => file.Path).ToList();
        var previewFile = orderedFiles.FirstOrDefault(file =>
            file.Path.EndsWith("/readme.txt", StringComparison.OrdinalIgnoreCase)
        );

        return View(
            new VirtualFilesPageModel
            {
                Files = orderedFiles,
                PreviewPath = previewFile?.Path,
                PreviewContent = previewFile == null ? null : ReadText(previewFile.Path)
            }
        );
    }

    [HttpGet]
    public virtual ActionResult Open(string path)
    {
        return ServeFile(path, download: false);
    }

    [HttpGet]
    public virtual ActionResult Download(string path)
    {
        return ServeFile(path, download: true);
    }

    protected virtual void CollectFiles(
        string directoryPath,
        ICollection<VirtualFileItemModel> files
    )
    {
        var contents = _virtualFileProvider.GetDirectoryContents(directoryPath);
        if (!contents.Exists)
        {
            return;
        }

        foreach (var content in contents)
        {
            if (string.IsNullOrWhiteSpace(content.Name))
            {
                continue;
            }

            var childPath = directoryPath.TrimEnd('/') + "/" + content.Name;

            if (content.IsDirectory)
            {
                CollectFiles(childPath, files);
                continue;
            }

            if (!content.Exists)
            {
                continue;
            }

            files.Add(
                new VirtualFileItemModel
                {
                    Path = childPath,
                    Name = content.Name,
                    Length = content.Length,
                    LastModified = content.LastModified,
                    ContentType = GetContentType(content.Name)
                }
            );
        }
    }

    protected virtual ActionResult ServeFile(string? path, bool download)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return HttpNotFound();
        }

        var file = _virtualFileProvider.GetFileInfo(path!);
        if (!file.Exists || file.IsDirectory)
        {
            return HttpNotFound();
        }

        var contentType = GetContentType(file.Name);
        var stream = file.CreateReadStream();

        return download
            ? File(stream, contentType, file.Name)
            : File(stream, contentType);
    }

    protected virtual string ReadText(string path)
    {
        var file = _virtualFileProvider.GetFileInfo(path);
        if (!file.Exists || file.IsDirectory)
        {
            return string.Empty;
        }

        using var stream = file.CreateReadStream();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    protected virtual string GetContentType(string fileName)
    {
        switch (Path.GetExtension(fileName).ToLowerInvariant())
        {
            case ".txt":
                return "text/plain; charset=utf-8";
            case ".md":
                return "text/markdown; charset=utf-8";
            case ".json":
                return "application/json; charset=utf-8";
            case ".css":
                return "text/css; charset=utf-8";
            case ".js":
                return "text/javascript; charset=utf-8";
            case ".html":
                return "text/html; charset=utf-8";
            default:
                return "application/octet-stream";
        }
    }
}
