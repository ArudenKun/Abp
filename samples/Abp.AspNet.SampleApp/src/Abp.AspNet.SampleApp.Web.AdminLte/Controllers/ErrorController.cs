using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;

namespace Abp.AspNet.SampleApp.Controllers;

[AllowAnonymous]
public class ErrorController : Controller
{
    public virtual ActionResult Index()
    {
        PrepareResponse(500);
        return View(
            "~/Views/Shared/Error.cshtml",
            new AbpMvcErrorViewModel { HttpStatusCode = 500 }
        );
    }

    public virtual ActionResult NotFound()
    {
        PrepareResponse(404);
        return View(
            "~/Views/Shared/NotFound.cshtml",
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
