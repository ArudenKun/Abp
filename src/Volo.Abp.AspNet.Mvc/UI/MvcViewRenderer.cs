using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Mvc.Html;
using System.Web.Routing;
using Volo.Abp;

namespace Volo.Abp.AspNet.Mvc.UI;

/// <summary>
/// Renders partial views and child actions to HTML strings without depending on
/// ASP.NET Core view components.
/// </summary>
public class MvcViewRenderer : IViewRenderer
{
    protected virtual ViewEngineCollection ViewEngines => System.Web.Mvc.ViewEngines.Engines;

    public virtual IHtmlString RenderPartial(
        ViewContext viewContext,
        string viewName,
        object? model = null)
    {
        Check.NotNull(viewContext, nameof(viewContext));
        Check.NotNullOrWhiteSpace(viewName, nameof(viewName));

        var controllerContext = viewContext.Controller?.ControllerContext ??
                                new ControllerContext(
                                    viewContext.RequestContext,
                                    new MvcRenderController()
                                );
        return RenderPartial(controllerContext, viewName, model);
    }

    public virtual IHtmlString RenderPartial(
        ControllerContext controllerContext,
        string viewName,
        object? model = null)
    {
        Check.NotNull(controllerContext, nameof(controllerContext));
        Check.NotNullOrWhiteSpace(viewName, nameof(viewName));

        var effectiveControllerContext = controllerContext;
        if (effectiveControllerContext.RequestContext == null)
        {
            if (effectiveControllerContext.HttpContext == null)
            {
                throw new AbpException(
                    $"Cannot render partial view '{viewName}' without an HTTP context."
                );
            }

            effectiveControllerContext = new ControllerContext(
                new RequestContext(
                    effectiveControllerContext.HttpContext,
                    effectiveControllerContext.RouteData ?? new RouteData()
                ),
                effectiveControllerContext.Controller
            );
        }

        var result = ViewEngines.FindPartialView(effectiveControllerContext, viewName);
        if (result == null || result.View == null)
        {
            var searchedLocations = result?.SearchedLocations == null
                ? string.Empty
                : " Searched locations: " +
                  string.Join(", ", result.SearchedLocations.ToArray());
            throw new AbpException(
                $"Could not find partial view '{viewName}'.{searchedLocations}"
            );
        }

        var writer = new StringWriter(CultureInfo.CurrentCulture);
        var viewData = new ViewDataDictionary(model);
        var tempData = new TempDataDictionary();
        var viewContext = new ViewContext(
            effectiveControllerContext,
            result.View,
            viewData,
            tempData,
            writer
        );

        try
        {
            result.View.Render(viewContext, writer);
            return new MvcHtmlString(writer.ToString());
        }
        finally
        {
            result.ViewEngine?.ReleaseView(effectiveControllerContext, result.View);
        }
    }

    public virtual IHtmlString RenderAction(
        ViewContext viewContext,
        string actionName,
        string controllerName,
        RouteValueDictionary? routeValues = null)
    {
        Check.NotNull(viewContext, nameof(viewContext));
        Check.NotNullOrWhiteSpace(actionName, nameof(actionName));
        Check.NotNullOrWhiteSpace(controllerName, nameof(controllerName));

        var htmlHelper = new HtmlHelper(
            viewContext,
            new SimpleViewDataContainer(viewContext.ViewData)
        );
        return htmlHelper.Action(actionName, controllerName, routeValues);
    }

    private sealed class SimpleViewDataContainer : IViewDataContainer
    {
        public SimpleViewDataContainer(ViewDataDictionary viewData)
        {
            ViewData = viewData;
        }

        public ViewDataDictionary ViewData { get; set; }
    }

    private sealed class MvcRenderController : Controller
    {
    }
}
