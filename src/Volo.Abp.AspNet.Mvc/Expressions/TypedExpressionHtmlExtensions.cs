using System;
using System.Linq.Expressions;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Mvc.Html;
using Volo.Abp.AspNet.Mvc.Expressions.Internals;

namespace Volo.Abp.AspNet.Mvc.Expressions;

/// <summary>
/// Strongly typed HtmlHelper extensions using controller action lambda expressions.
/// </summary>
public static class TypedExpressionHtmlExtensions
{
    public static MvcForm BeginForm<TController>(
        this HtmlHelper htmlHelper,
        Expression<Action<TController>> action,
        FormMethod method = FormMethod.Post,
        object? routeValues = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.BeginForm(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            method,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcForm BeginForm<TController>(
        this HtmlHelper htmlHelper,
        Expression<Func<TController, Task>> action,
        FormMethod method = FormMethod.Post,
        object? routeValues = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.BeginForm(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            method,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcHtmlString ActionLink<TController>(
        this HtmlHelper htmlHelper,
        string linkText,
        Expression<Action<TController>> action,
        object? routeValues = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.ActionLink(
            linkText,
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static MvcHtmlString ActionLink<TController>(
        this HtmlHelper htmlHelper,
        string linkText,
        Expression<Func<TController, Task>> action,
        object? routeValues = null,
        object? htmlAttributes = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.ActionLink(
            linkText,
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues,
            HtmlHelper.AnonymousObjectToHtmlAttributes(htmlAttributes)
        );
    }

    public static void RenderAction<TController>(
        this HtmlHelper htmlHelper,
        Expression<Action<TController>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        htmlHelper.RenderAction(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }

    public static void RenderAction<TController>(
        this HtmlHelper htmlHelper,
        Expression<Func<TController, Task>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        htmlHelper.RenderAction(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }

    public static MvcHtmlString Action<TController>(
        this HtmlHelper htmlHelper,
        Expression<Action<TController>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.Action(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }

    public static MvcHtmlString Action<TController>(
        this HtmlHelper htmlHelper,
        Expression<Func<TController, Task>> action,
        object? routeValues = null)
        where TController : Controller
    {
        if (htmlHelper == null)
        {
            throw new ArgumentNullException(nameof(htmlHelper));
        }

        var routeInformation = TypedExpressionRouteResolver.FromExpression<TController>(action, routeValues);
        return htmlHelper.Action(
            routeInformation.ActionName,
            routeInformation.ControllerName,
            routeInformation.RouteValues
        );
    }
}
