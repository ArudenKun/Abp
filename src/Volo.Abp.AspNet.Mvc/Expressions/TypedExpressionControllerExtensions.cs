using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions;

/// <summary>
/// Strongly typed redirect extensions using controller action lambda expressions.
/// </summary>
public static class TypedExpressionControllerExtensions
{
    public static RedirectToRouteResult RedirectToAction<TController>(
        this TController controller,
        Expression<Action<TController>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TController>(action, routeValues, permanent: false);
    }

    public static RedirectToRouteResult RedirectToAction<TController>(
        this TController controller,
        Expression<Func<TController, Task>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TController>(action, routeValues, permanent: false);
    }

    public static RedirectToRouteResult RedirectToAction<TRedirectController>(
        this Controller controller,
        Expression<Action<TRedirectController>> action,
        object? routeValues = null)
        where TRedirectController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TRedirectController>(action, routeValues, permanent: false);
    }

    public static RedirectToRouteResult RedirectToAction<TRedirectController>(
        this Controller controller,
        Expression<Func<TRedirectController, Task>> action,
        object? routeValues = null)
        where TRedirectController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TRedirectController>(action, routeValues, permanent: false);
    }

    public static RedirectToRouteResult RedirectToActionPermanent<TController>(
        this TController controller,
        Expression<Action<TController>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TController>(action, routeValues, permanent: true);
    }

    public static RedirectToRouteResult RedirectToActionPermanent<TController>(
        this TController controller,
        Expression<Func<TController, Task>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TController>(action, routeValues, permanent: true);
    }

    public static RedirectToRouteResult RedirectToActionPermanent<TRedirectController>(
        this Controller controller,
        Expression<Action<TRedirectController>> action,
        object? routeValues = null)
        where TRedirectController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TRedirectController>(action, routeValues, permanent: true);
    }

    public static RedirectToRouteResult RedirectToActionPermanent<TRedirectController>(
        this Controller controller,
        Expression<Func<TRedirectController, Task>> action,
        object? routeValues = null)
        where TRedirectController : Controller
    {
        if (controller == null)
        {
            throw new ArgumentNullException(nameof(controller));
        }

        return GetRedirectResult<TRedirectController>(action, routeValues, permanent: true);
    }

    private static RedirectToRouteResult GetRedirectResult<TController>(
        LambdaExpression action,
        object? routeValues,
        bool permanent)
        where TController : Controller
    {
        var values = TypedExpressionRouteResolver.GetRedirectRouteValues<TController>(action, routeValues);
        return new RedirectToRouteResult(null, values, permanent);
    }
}
