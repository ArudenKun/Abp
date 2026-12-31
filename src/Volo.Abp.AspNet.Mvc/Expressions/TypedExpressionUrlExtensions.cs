using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions;

/// <summary>
/// Strongly typed URL generation extensions using controller action lambda expressions.
/// Inspired by System.Web.Mvc.Expressions (MIT, Copyright (c) 2014 Ivaylo Kenov).
/// </summary>
public static class TypedExpressionUrlExtensions
{
    public static string Action<TController>(
        this UrlHelper urlHelper,
        Expression<Action<TController>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (urlHelper == null)
        {
            throw new ArgumentNullException(nameof(urlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return urlHelper.Action(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }

    public static string Action<TController>(
        this UrlHelper urlHelper,
        Expression<Func<TController, Task>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (urlHelper == null)
        {
            throw new ArgumentNullException(nameof(urlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return urlHelper.Action(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }
}
