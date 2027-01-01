using System.Web.Mvc;
using Microsoft.Extensions.Options;
using Volo.Abp.Http;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Creates the MVC view result used for HTML error and not-found pages.
/// </summary>
public class AbpMvcErrorPageResultFactory
{
    protected AbpAspNetMvcOptions Options { get; }

    public AbpMvcErrorPageResultFactory(IOptions<AbpAspNetMvcOptions> options)
    {
        Options = options.Value;
    }

    public virtual ViewResult CreateErrorViewResult(
        int statusCode,
        RemoteServiceErrorInfo? errorInfo = null,
        bool isUserFriendly = false)
    {
        var viewName = statusCode == 404
            ? Options.NotFoundViewPath
            : Options.ErrorViewPath;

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
