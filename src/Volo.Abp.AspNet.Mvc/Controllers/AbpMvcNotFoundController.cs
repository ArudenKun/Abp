using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;

namespace Volo.Abp.AspNet.Mvc.Controllers;

internal sealed class AbpMvcNotFoundController : Controller
{
    private readonly AbpMvcErrorPageResultFactory _resultFactory;

    public AbpMvcNotFoundController(AbpMvcErrorPageResultFactory resultFactory)
    {
        _resultFactory = resultFactory;
    }

    protected override bool DisableAsyncSupport => true;

    protected override void ExecuteCore()
    {
        AbpMvcNotFoundPageRenderer.Render(this, ControllerContext, _resultFactory);
    }
}

internal static class AbpMvcNotFoundPageRenderer
{
    public static void Render(
        Controller controller,
        ControllerContext controllerContext,
        AbpMvcErrorPageResultFactory resultFactory)
    {
        var response = controllerContext.HttpContext.Response;
        response.StatusCode = 404;
        response.ContentType = "text/html; charset=utf-8";
        response.TrySkipIisCustomErrors = true;
        response.SuppressFormsAuthenticationRedirect = true;

        var result = resultFactory.CreateErrorViewResult(404);
        result.TempData = controller.TempData;
        result.ExecuteResult(controllerContext);
    }
}
