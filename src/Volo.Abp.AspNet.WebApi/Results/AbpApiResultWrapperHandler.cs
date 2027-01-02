using System.IO;
using System.Net.Http;
using System.Net.Http.Formatting;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Volo.Abp.AspNet.Models;
using Volo.Abp.Content;

namespace Volo.Abp.AspNet.WebApi.Results;

/// <summary>
/// Converts <see cref="IRemoteStreamContent"/> results into streamed file responses and wraps
/// successful Web API 2 responses in the legacy <see cref="AjaxResponse"/> envelope when
/// <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/> is enabled.
/// Modern ABP behavior (the default) returns results as-is.
/// </summary>
public class AbpApiResultWrapperHandler : DelegatingHandler
{
    private readonly HttpConfiguration _configuration;
    private readonly bool _wrapOnSuccess;

    public AbpApiResultWrapperHandler(HttpConfiguration configuration, bool wrapOnSuccess)
    {
        _configuration = Check.NotNull(configuration, nameof(configuration));
        _wrapOnSuccess = wrapOnSuccess;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (response == null || !response.IsSuccessStatusCode)
        {
            return response!;
        }

        if (response.Content != null &&
            response.TryGetContentValue(out object resultObject) &&
            resultObject is IRemoteStreamContent remoteStreamContent)
        {
            response.Content = CreateRemoteStreamContent(remoteStreamContent);
            return response;
        }

        if (!_wrapOnSuccess || response.Content == null)
        {
            return response;
        }

        if (!response.TryGetContentValue(out resultObject))
        {
            return response;
        }

        if (resultObject is AjaxResponseBase)
        {
            return response;
        }

        response.Content = new ObjectContent<AjaxResponse>(
            resultObject == null ? new AjaxResponse() : new AjaxResponse(resultObject),
            _configuration.Formatters.JsonFormatter
        );

        return response;
    }

    private static HttpContent CreateRemoteStreamContent(IRemoteStreamContent remoteStreamContent)
    {
        Check.NotNull(remoteStreamContent, nameof(remoteStreamContent));

        var stream = remoteStreamContent.GetStream() ?? Stream.Null;
        var content = new StreamContent(stream);

        if (!string.IsNullOrWhiteSpace(remoteStreamContent.ContentType))
        {
            if (MediaTypeHeaderValue.TryParse(remoteStreamContent.ContentType, out var mediaType))
            {
                content.Headers.ContentType = mediaType;
            }
            else
            {
                content.Headers.TryAddWithoutValidation("Content-Type", remoteStreamContent.ContentType);
            }
        }
        else
        {
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        }

        if (!string.IsNullOrWhiteSpace(remoteStreamContent.FileName))
        {
            content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileName = remoteStreamContent.FileName
            };
        }

        var contentLength = remoteStreamContent.ContentLength;
        if (!contentLength.HasValue && stream.CanSeek && stream.Position <= stream.Length)
        {
            contentLength = stream.Length - stream.Position;
        }

        if (contentLength.HasValue)
        {
            content.Headers.ContentLength = contentLength.Value;
        }

        return content;
    }
}
