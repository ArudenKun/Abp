using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Extensions;

/// <summary>
/// Shared helpers for MVC action metadata.
/// </summary>
public static class AbpMvcActionHelper
{
    /// <summary>
    /// <see cref="HttpContextBase.Items"/> key under which the current action descriptor is stored.
    /// </summary>
    public const string ActionDescriptorItemsKey = "__AbpActionDescriptor";

    /// <summary>
    /// Stores the current action descriptor for later use (for example by exception filters,
    /// since MVC 5 <see cref="ExceptionContext"/> does not expose the action descriptor).
    /// </summary>
    public static void SetActionDescriptor(HttpContextBase? httpContext, ActionDescriptor? actionDescriptor)
    {
        if (httpContext == null || actionDescriptor == null)
        {
            return;
        }

        httpContext.Items[ActionDescriptorItemsKey] = actionDescriptor;
    }

    /// <summary>
    /// Gets the current action descriptor from <see cref="HttpContextBase.Items"/> or resolves it
    /// from the controller type and route data as a fallback.
    /// </summary>
    public static ActionDescriptor? GetActionDescriptor(ControllerContext? context)
    {
        if (context == null)
        {
            return null;
        }

        if (context.HttpContext?.Items[ActionDescriptorItemsKey] is ActionDescriptor descriptor)
        {
            return descriptor;
        }

        if (context.Controller == null)
        {
            return null;
        }

        var controllerType = context.Controller.GetType();
        var actionName = context.RouteData?.Values["action"] as string;
        if (string.IsNullOrEmpty(actionName))
        {
            return null;
        }

        try
        {
            var controllerDescriptor = new ReflectedControllerDescriptor(controllerType);
            return controllerDescriptor.FindAction(context, actionName);
        }
        catch
        {
            return null;
        }
    }
    /// <summary>
    /// Returns true if the action is expected to produce a JSON result.
    /// </summary>
    public static bool IsJsonResult(MethodInfo? methodInfo)
    {
        if (methodInfo == null)
        {
            return false;
        }

        return typeof(JsonResult).IsAssignableFrom(methodInfo.ReturnType) ||
               typeof(Task<JsonResult>).IsAssignableFrom(methodInfo.ReturnType);
    }

    /// <summary>
    /// Returns true if the current request is an AJAX request or explicitly accepts JSON.
    /// </summary>
    public static bool ShouldReturnJson(HttpContextBase? httpContext, MethodInfo? methodInfo)
    {
        return IsJsonResult(methodInfo) || IsJsonRequest(httpContext);
    }

    /// <summary>
    /// Returns true if the current request is an AJAX request or explicitly accepts JSON.
    /// </summary>
    public static bool IsJsonRequest(HttpContextBase? httpContext)
    {
        if (httpContext == null)
        {
            return false;
        }

        if (httpContext.Request.IsAjaxRequest())
        {
            return true;
        }

        var accept = httpContext.Request.Headers["Accept"];
        return !string.IsNullOrEmpty(accept) &&
               accept.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Returns true when an unhandled exception for this request should render the HTML error page
    /// instead of being left to the API/static-file pipeline.
    /// </summary>
    public static bool IsHtmlErrorPageRequest(HttpContextBase? httpContext)
    {
        if (httpContext?.Request == null || IsJsonRequest(httpContext))
        {
            return false;
        }

        var path = httpContext.Request.Path;
        if (string.IsNullOrEmpty(path))
        {
            return true;
        }

        if (IsNonHtmlPath(path!))
        {
            return false;
        }

        var extension = System.IO.Path.GetExtension(path!);
        return !IsStaticAssetExtension(extension);
    }

    private static bool IsNonHtmlPath(string path)
    {
        foreach (var prefix in NonHtmlPathPrefixes)
        {
            if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsStaticAssetExtension(string? extension)
    {
        if (string.IsNullOrEmpty(extension))
        {
            return false;
        }

        foreach (var staticExtension in StaticAssetExtensions)
        {
            if (extension!.Equals(staticExtension, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static readonly string[] NonHtmlPathPrefixes =
    {
        "/api",
        "/signalr",
        "/Abp",
        "/hangfire",
        "/swagger",
        "/wwwroot",
        "/Error",
        "/.well-known",
        "/devtools",
        "/__bundles"
    };

    private static readonly string[] StaticAssetExtensions =
    {
        ".css",
        ".js",
        ".mjs",
        ".map",
        ".json",
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".webp",
        ".svg",
        ".ico",
        ".woff",
        ".woff2",
        ".ttf",
        ".eot",
        ".otf",
        ".txt",
        ".xml",
        ".html",
        ".htm",
        ".wasm"
    };

    /// <summary>
    /// Returns true if MVC's <see cref="AllowAnonymousAttribute"/> or modern
    /// <see cref="IAllowAnonymous"/> marks the action or controller as anonymous.
    /// </summary>
    public static bool IsAllowAnonymous(ActionDescriptor actionDescriptor, MethodInfo? methodInfo)
    {
        Check.NotNull(actionDescriptor, nameof(actionDescriptor));

        if (actionDescriptor.IsDefined(typeof(System.Web.Mvc.AllowAnonymousAttribute), true) ||
            actionDescriptor.ControllerDescriptor.IsDefined(typeof(System.Web.Mvc.AllowAnonymousAttribute), true))
        {
            return true;
        }

        var controllerType = actionDescriptor.ControllerDescriptor.ControllerType;

        if (methodInfo != null)
        {
            if (methodInfo.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any())
            {
                return true;
            }

            if (controllerType != null)
            {
                var effectiveMethod = GetEffectiveMethodInfo(controllerType, methodInfo);
                if (effectiveMethod != null &&
                    effectiveMethod.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any())
                {
                    return true;
                }
            }
        }

        return controllerType != null &&
               controllerType.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any();
    }

    /// <summary>
    /// Returns true if <see cref="DisableValidationAttribute"/> is applied to the action,
    /// controller, or the effective (derived) action method.
    /// </summary>
    public static bool IsValidationDisabled(
        Controller controller,
        ActionDescriptor actionDescriptor,
        MethodInfo methodInfo)
    {
        Check.NotNull(controller, nameof(controller));
        Check.NotNull(actionDescriptor, nameof(actionDescriptor));
        Check.NotNull(methodInfo, nameof(methodInfo));

        if (actionDescriptor.IsDefined(typeof(DisableValidationAttribute), true) ||
            controller.GetType().IsDefined(typeof(DisableValidationAttribute), true) ||
            methodInfo.IsDefined(typeof(DisableValidationAttribute), true))
        {
            return true;
        }

        var effectiveMethod = GetEffectiveMethodInfo(controller.GetType(), methodInfo);
        return effectiveMethod != null &&
               effectiveMethod.IsDefined(typeof(DisableValidationAttribute), true);
    }

    /// <summary>
    /// Finds the overridden method on the concrete controller type when the action descriptor
    /// points to a base class method.
    /// </summary>
    public static MethodInfo? GetEffectiveMethodInfo(Type controllerType, MethodInfo methodInfo)
    {
        if (methodInfo.DeclaringType == controllerType)
        {
            return null;
        }

        var targetParamTypes = methodInfo.GetParameters().Select(p => p.ParameterType).ToArray();
        var targetGenericCount = methodInfo.IsGenericMethod ? methodInfo.GetGenericArguments().Length : 0;

        return controllerType
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(method =>
                method.DeclaringType == controllerType &&
                method.Name == methodInfo.Name &&
                method.ReturnType == methodInfo.ReturnType &&
                (method.IsGenericMethod ? method.GetGenericArguments().Length : 0) == targetGenericCount &&
                method.GetParameters().Select(p => p.ParameterType).SequenceEqual(targetParamTypes)
            );
    }
}
