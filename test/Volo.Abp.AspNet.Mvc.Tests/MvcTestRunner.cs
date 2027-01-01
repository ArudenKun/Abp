using System;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Mvc.Async;
using System.Web.Routing;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Mvc.Tests;

internal sealed class MvcExecutionResult
{
    public HttpContextBase HttpContext { get; }

    public FakeResponseState Response { get; }

    public IController? Controller { get; }

    public Exception? Exception { get; }

    public MvcExecutionResult(
        HttpContextBase httpContext,
        FakeResponseState response,
        IController? controller,
        Exception? exception)
    {
        HttpContext = httpContext;
        Response = response;
        Controller = controller;
        Exception = exception;
    }
}

internal sealed class NullTempDataProvider : ITempDataProvider
{
    public System.Collections.Generic.IDictionary<string, object> LoadTempData(ControllerContext controllerContext)
    {
        return new System.Collections.Generic.Dictionary<string, object>();
    }

    public void SaveTempData(ControllerContext controllerContext, System.Collections.Generic.IDictionary<string, object> values)
    {
    }
}

internal sealed class NoOpViewEngine : IViewEngine
{
    public static NoOpViewEngine Instance { get; } = new NoOpViewEngine();

    public ViewEngineResult FindPartialView(
        ControllerContext controllerContext,
        string partialViewName,
        bool useCache)
    {
        return new ViewEngineResult(NoOpView.Instance, this);
    }

    public ViewEngineResult FindView(
        ControllerContext controllerContext,
        string viewName,
        string masterName,
        bool useCache)
    {
        return new ViewEngineResult(NoOpView.Instance, this);
    }

    public void ReleaseView(ControllerContext controllerContext, IView view)
    {
    }
}

internal static class MvcTestRunner
{
    static MvcTestRunner()
    {
        if (!ViewEngines.Engines.OfType<NoOpViewEngine>().Any())
        {
            ViewEngines.Engines.Insert(0, NoOpViewEngine.Instance);
        }
    }

    public static async Task<MvcExecutionResult> ExecuteAsync(
        IOwinContext owinContext,
        string controllerName,
        string actionName = "Index",
        Action<Controller>? configureController = null,
        bool isChildAction = false)
    {
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out var responseState);

        var routeData = new RouteData();
        routeData.Values["controller"] = controllerName;
        routeData.Values["action"] = actionName;

        if (isChildAction)
        {
            routeData.DataTokens["ParentActionViewContext"] = new object();
        }

        var requestContext = new RequestContext(httpContext, routeData);
        var controllerFactory = ControllerBuilder.Current.GetControllerFactory();

        IController? controller = null;
        Exception? exception = null;

        try
        {
            controller = controllerFactory.CreateController(requestContext, controllerName);

            if (controller is Controller mvcController)
            {
                mvcController.TempDataProvider = new NullTempDataProvider();
                mvcController.ValidateRequest = false;

                var values = new NameValueCollection();
                var query = owinContext.Request.QueryString.HasValue
                    ? HttpUtility.ParseQueryString(owinContext.Request.QueryString.Value)
                    : new NameValueCollection();
                values.Add(query);

                mvcController.ValueProvider = new NameValueCollectionValueProvider(
                    values,
                    CultureInfo.CurrentCulture
                );

                configureController?.Invoke(mvcController);
            }

            // MvcHandler always executes controllers through IAsyncController (Controller implements it).
            if (controller is IAsyncController asyncController)
            {
                await ExecuteAsyncController(asyncController, requestContext);
            }
            else
            {
                controller.Execute(requestContext);
            }
        }
        catch (Exception ex)
        {
            exception = ex;
        }
        finally
        {
            if (controller != null)
            {
                controllerFactory.ReleaseController(controller);
            }
        }

        return new MvcExecutionResult(httpContext, responseState, controller, exception);
    }

    private static Task ExecuteAsyncController(IAsyncController controller, RequestContext requestContext)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            controller.BeginExecute(requestContext, asyncResult =>
            {
                try
                {
                    controller.EndExecute(asyncResult);
                    completion.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }, null);
        }
        catch (Exception ex)
        {
            completion.TrySetException(ex);
        }

        return completion.Task;
    }
}
