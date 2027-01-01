using Microsoft.Extensions.Options;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;

namespace Abp.AspNet.SampleApp.Controllers;

[AllowAnonymous]
public class ErrorController : Controller
{
    private readonly AbpErrorPageOptions _errorPageOptions;
    private readonly AbpAspNetMvcOptions _mvcOptions;

    public ErrorController(
        IOptions<AbpErrorPageOptions> errorPageOptions,
        IOptions<AbpAspNetMvcOptions> mvcOptions)
    {
        _errorPageOptions = errorPageOptions.Value;
        _mvcOptions = mvcOptions.Value;
    }

    public virtual ActionResult Index(int? httpStatusCode = null)
    {
        var statusCode = httpStatusCode ?? 500;
        PrepareResponse(statusCode);
        return View(
            _errorPageOptions.GetErrorViewUrl(statusCode) ?? _mvcOptions.ErrorViewPath,
            new AbpMvcErrorViewModel { HttpStatusCode = statusCode }
        );
    }

    public virtual ActionResult NotFound()
    {
        PrepareResponse(404);
        return View(
            _errorPageOptions.GetErrorViewUrl(404) ?? _mvcOptions.NotFoundViewPath,
            new AbpMvcErrorViewModel { HttpStatusCode = 404 }
        );
    }

    private void PrepareResponse(int statusCode)
    {
        Response.StatusCode = statusCode;
        Response.ContentType = "text/html; charset=utf-8";
        Response.TrySkipIisCustomErrors = true;
        Response.SuppressFormsAuthenticationRedirect = true;
    }
}