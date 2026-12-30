using System.Net.Http;
using System.Net.Http.Formatting;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http;
using Volo.Abp.AspNet.Models;

namespace Volo.Abp.AspNet.WebApi.Results;

/// <summary>
/// Wraps successful Web API 2 responses in the legacy <see cref="AjaxResponse"/> envelope when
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

        if (!_wrapOnSuccess || response == null || !response.IsSuccessStatusCode)
        {
            return response!;
        }

        if (response.Content == null)
        {
            return response;
        }

        if (!response.TryGetContentValue(out object resultObject))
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
}
