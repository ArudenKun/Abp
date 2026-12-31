using System;
using System.Linq.Expressions;
using System.Reflection;
using System.Web.Mvc;
using System.Web.Routing;

namespace Volo.Abp.AspNet.Mvc.Expressions.Internals;

internal sealed class TypedRouteInformation
{
    public TypedRouteInformation(string actionName, string controllerName, RouteValueDictionary routeValues)
    {
        ActionName = actionName;
        ControllerName = controllerName;
        RouteValues = routeValues;
    }

    public string ActionName { get; }

    public string ControllerName { get; }

    public RouteValueDictionary RouteValues { get; }
}

internal static class TypedExpressionRouteResolver
{
    public static TypedRouteInformation FromExpression<TController>(
        LambdaExpression actionExpression,
        object? routeValues = null)
        where TController : Controller
    {
        var methodCallExpression = GetActionMethodCall(actionExpression);
        ValidateControllerAction<TController>(methodCallExpression.Method);
        var controllerType = typeof(TController);
        var actionName = TypedExpressionMetadataCache.GetActionName(methodCallExpression);
        var controllerName = TypedExpressionMetadataCache.GetControllerName(controllerType);
        var areaName = TypedExpressionMetadataCache.GetAreaName(controllerType);

        var values = new RouteValueDictionary(routeValues);
        ProcessParameters(values, methodCallExpression);
        if (!string.IsNullOrEmpty(areaName))
        {
            values["area"] = areaName;
        }

        return new TypedRouteInformation(actionName, controllerName, values);
    }

    public static RouteValueDictionary GetRedirectRouteValues<TController>(
        LambdaExpression actionExpression,
        object? routeValues = null)
        where TController : Controller
    {
        var methodCallExpression = GetActionMethodCall(actionExpression);
        ValidateControllerAction<TController>(methodCallExpression.Method);
        var controllerType = typeof(TController);
        var values = new RouteValueDictionary(routeValues);

        var areaName = TypedExpressionMetadataCache.GetAreaName(controllerType);
        if (!string.IsNullOrEmpty(areaName))
        {
            values["area"] = areaName;
        }

        values["Controller"] = TypedExpressionMetadataCache.GetControllerName(controllerType);
        values["Action"] = TypedExpressionMetadataCache.GetActionName(methodCallExpression);
        ProcessParameters(values, methodCallExpression);

        return values;
    }

    public static MethodCallExpression GetActionMethodCall(LambdaExpression actionExpression)
    {
        if (actionExpression == null)
        {
            throw new ArgumentNullException(nameof(actionExpression));
        }

        var body = UnwrapConversions(actionExpression.Body);
        if (body is not MethodCallExpression methodCallExpression || methodCallExpression.Object == null)
        {
            throw new ArgumentException(
                "Expression must be an instance controller method call expression.",
                nameof(actionExpression)
            );
        }

        return methodCallExpression;
    }

    private static void ValidateControllerAction<TController>(MethodInfo method)
        where TController : Controller
    {
        var declaringType = method.DeclaringType;
        if (declaringType == null ||
            !typeof(Controller).IsAssignableFrom(declaringType) ||
            !declaringType.IsAssignableFrom(typeof(TController)))
        {
            throw new ArgumentException(
                $"Method '{method.Name}' is not declared on controller type '{typeof(TController).FullName}'."
            );
        }

        if (method.GetCustomAttribute<NonActionAttribute>() != null)
        {
            throw new ArgumentException(
                $"Method '{method.Name}' is marked with {nameof(NonActionAttribute)} and cannot be used as an action."
            );
        }
    }

    private static Expression UnwrapConversions(Expression expression)
    {
        while (expression is UnaryExpression unaryExpression &&
               (unaryExpression.NodeType == ExpressionType.Convert ||
                unaryExpression.NodeType == ExpressionType.ConvertChecked ||
                unaryExpression.NodeType == ExpressionType.TypeAs))
        {
            expression = unaryExpression.Operand;
        }

        return expression;
    }

    private static void ProcessParameters(RouteValueDictionary values, MethodCallExpression methodCallExpression)
    {
        var parameters = methodCallExpression.Method.GetParameters();
        var arguments = methodCallExpression.Arguments;
        if (parameters.Length != arguments.Count)
        {
            throw new ArgumentException(
                "Action expression argument count does not match the controller method parameters.",
                nameof(methodCallExpression)
            );
        }

        for (var i = 0; i < parameters.Length; i++)
        {
            var value = TypedExpressionArgumentEvaluator.GetArgumentValue(arguments[i]);
            if (value == null)
            {
                continue;
            }

            values[parameters[i].Name ?? ("p" + i)] = value;
        }
    }
}
