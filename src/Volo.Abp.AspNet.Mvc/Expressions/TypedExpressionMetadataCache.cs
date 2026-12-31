using System;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.Expressions.Internals;

internal static class TypedExpressionMetadataCache
{
    private const string ControllerSuffix = "Controller";

    private static readonly ConcurrentDictionary<MethodInfo, string> ActionNames = new();
    private static readonly ConcurrentDictionary<Type, string> ControllerNames = new();
    private static readonly ConcurrentDictionary<Type, string> AreaNames = new();

    public static string GetActionName(MethodCallExpression methodCallExpression)
    {
        return ActionNames.GetOrAdd(methodCallExpression.Method, static method =>
        {
            var actionNameAttribute = method.GetCustomAttribute<ActionNameAttribute>();
            return !string.IsNullOrWhiteSpace(actionNameAttribute?.Name)
                ? actionNameAttribute!.Name!
                : method.Name;
        });
    }

    public static string GetControllerName(Type controllerType)
    {
        if (controllerType == null)
        {
            throw new ArgumentNullException(nameof(controllerType));
        }

        return ControllerNames.GetOrAdd(controllerType, static type =>
        {
            var typeName = type.Name;
            if (!typeName.EndsWith(ControllerSuffix, StringComparison.Ordinal) ||
                typeName.Length <= ControllerSuffix.Length)
            {
                throw new ArgumentException(
                    $"Controller type '{type.FullName}' must have a name ending with '{ControllerSuffix}'.",
                    nameof(controllerType)
                );
            }

            return typeName.Substring(0, typeName.Length - ControllerSuffix.Length);
        });
    }

    public static string GetAreaName(Type controllerType)
    {
        if (controllerType == null)
        {
            throw new ArgumentNullException(nameof(controllerType));
        }

        return AreaNames.GetOrAdd(controllerType, static type =>
        {
            var routeAreaAttribute = type.GetCustomAttribute<RouteAreaAttribute>();
            if (routeAreaAttribute != null)
            {
                return routeAreaAttribute.AreaName ?? string.Empty;
            }

            var namespaceParts = (type.Namespace ?? string.Empty).Split('.');
            for (var i = 0; i < namespaceParts.Length - 1; i++)
            {
                if (string.Equals(namespaceParts[i], "Areas", StringComparison.OrdinalIgnoreCase))
                {
                    return namespaceParts[i + 1];
                }
            }

            return string.Empty;
        });
    }
}
