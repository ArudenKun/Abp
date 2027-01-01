using System.Web.Mvc;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.Http;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Creates the MVC view result used for HTML error and not-found pages.
/// </summary>
public class AbpMvcErrorPageResultFactory
{
    protected AbpAspNetMvcOptions Options { get; }
    protected AbpErrorPageOptions ErrorPageOptions { get; }

    public AbpMvcErrorPageResultFactory(
        IOptions<AbpAspNetMvcOptions> options,
        IOptions<AbpErrorPageOptions> errorPageOptions)
    {
        Options = options.Value;
        ErrorPageOptions = errorPageOptions.Value;
    }

    public virtual ViewResult CreateErrorViewResult(
        int statusCode,
        RemoteServiceErrorInfo? errorInfo = null,
        bool isUserFriendly = false)
    {
        var viewName = ErrorPageOptions.GetErrorViewUrl(statusCode) ??
                       (statusCode == 404
                           ? Options.NotFoundViewPath
                           : Options.ErrorViewPath);

        return new ViewResult
        {
            ViewName = viewName,
            ViewData = new ViewDataDictionary<AbpMvcErrorViewModel>(
                new AbpMvcErrorViewModel
                {
                    HttpStatusCode = statusCode,
                    ErrorInfo = errorInfo,
                    IsUserFriendly = isUserFriendly
                }
            )
        };
    }
}
