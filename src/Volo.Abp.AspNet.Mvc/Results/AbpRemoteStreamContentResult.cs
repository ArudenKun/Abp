using System;
using System.IO;
using System.Web.Mvc;
using Volo.Abp.Content;

namespace Volo.Abp.AspNet.Mvc.Results;

/// <summary>
/// Streams an <see cref="IRemoteStreamContent"/> as an MVC 5 file result.
/// </summary>
public class AbpRemoteStreamContentResult : FileStreamResult
{
    private readonly IRemoteStreamContent _content;

    public AbpRemoteStreamContentResult(IRemoteStreamContent content)
        : base(GetStream(content), GetContentType(content))
    {
        if (!string.IsNullOrWhiteSpace(content.FileName))
        {
            FileDownloadName = content.FileName;
        }

        _content = content;
    }

    public override void ExecuteResult(ControllerContext context)
    {
        try
        {
            base.ExecuteResult(context);
        }
        finally
        {
            _content.Dispose();
        }
    }

    private static Stream GetStream(IRemoteStreamContent content)
    {
        if (content == null)
        {
            throw new ArgumentNullException(nameof(content));
        }

        return content.GetStream() ?? Stream.Null;
    }

    private static string GetContentType(IRemoteStreamContent content)
    {
        if (content == null)
        {
            throw new ArgumentNullException(nameof(content));
        }

        return string.IsNullOrWhiteSpace(content.ContentType)
            ? "application/octet-stream"
            : content.ContentType;
    }
}
