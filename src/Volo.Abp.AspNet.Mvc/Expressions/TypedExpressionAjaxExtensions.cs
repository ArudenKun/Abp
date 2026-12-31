using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Mvc.Ajax;
using System.Web.Mvc.Html;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions;

/// <summary>
/// Strongly typed AjaxHelper extensions using controller action lambda expressions.
/// </summary>
public static class TypedExpressionAjaxExtensions
{
    public static MvcForm BeginForm<TController>(
        this AjaxHelper ajaxHelper,
        Expression<Action<TController>> action,
        object? routeValues = null,
        AjaxOptions? ajaxOptions = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (ajaxHelper == null)
        {
            throw new ArgumentNullException(nameof(ajaxHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return ajaxHelper.BeginForm(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            ajaxOptions,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcForm BeginForm<TController>(
        this AjaxHelper ajaxHelper,
        Expression<Func<TController, Task>> action,
        object? routeValues = null,
        AjaxOptions? ajaxOptions = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (ajaxHelper == null)
        {
            throw new ArgumentNullException(nameof(ajaxHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return ajaxHelper.BeginForm(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            ajaxOptions,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcHtmlString ActionLink<TController>(
        this AjaxHelper ajaxHelper,
        string linkText,
        Expression<Action<TController>> action,
        object? routeValues = null,
        AjaxOptions? ajaxOptions = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (ajaxHelper == null)
        {
            throw new ArgumentNullException(nameof(ajaxHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return ajaxHelper.ActionLink(
            linkText,
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            ajaxOptions,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcHtmlString ActionLink<TController>(
        this AjaxHelper ajaxHelper,
        string linkText,
        Expression<Func<TController, Task>> action,
        object? routeValues = null,
        AjaxOptions? ajaxOptions = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (ajaxHelper == null)
        {
            throw new ArgumentNullException(nameof(ajaxHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return ajaxHelper.ActionLink(
            linkText,
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            ajaxOptions,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }
}
