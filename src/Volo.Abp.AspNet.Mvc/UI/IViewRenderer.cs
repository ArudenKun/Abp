using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace Volo.Abp.AspNet.Mvc.UI;

/// <summary>
/// Shared MVC 5 partial/child-action rendering abstraction used by UI composition
/// features (toolbars, layout hooks and widgets).
/// </summary>
public interface IViewRenderer
{
    IHtmlString RenderPartial(ViewContext viewContext, string viewName, object? model = null);

    IHtmlString RenderPartial(ControllerContext controllerContext, string viewName, object? model = null);

    IHtmlString RenderAction(
        ViewContext viewContext,
        string actionName,
        string controllerName,
        RouteValueDictionary? routeValues = null);
}
