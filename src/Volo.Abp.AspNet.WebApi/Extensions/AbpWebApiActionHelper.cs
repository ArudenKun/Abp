using System;
using System.Linq;
using System.Reflection;
using System.Web.Http;
using System.Web.Http.Controllers;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.WebApi.Extensions;

/// <summary>
/// Shared helpers for Web API 2 action metadata.
/// </summary>
public static class AbpWebApiActionHelper
{
    public static MethodInfo? GetMethodInfoOrNull(this HttpActionDescriptor? actionDescriptor)
    {
        return actionDescriptor is ReflectedHttpActionDescriptor reflected
            ? reflected.MethodInfo
            : null;
    }

    public static bool IsAllowAnonymous(HttpActionDescriptor actionDescriptor, MethodInfo? methodInfo)
    {
        Check.NotNull(actionDescriptor, nameof(actionDescriptor));

        if (actionDescriptor.GetCustomAttributes<System.Web.Http.AllowAnonymousAttribute>(true).Any() ||
            actionDescriptor.ControllerDescriptor.GetCustomAttributes<System.Web.Http.AllowAnonymousAttribute>(true).Any())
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

    public static bool IsValidationDisabled(HttpActionDescriptor actionDescriptor, MethodInfo? methodInfo)
    {
        Check.NotNull(actionDescriptor, nameof(actionDescriptor));

        if (actionDescriptor.GetCustomAttributes<DisableValidationAttribute>(true).Any() ||
            actionDescriptor.ControllerDescriptor.GetCustomAttributes<DisableValidationAttribute>(true).Any())
        {
            return true;
        }

        if (methodInfo == null)
        {
            return false;
        }

        if (methodInfo.IsDefined(typeof(DisableValidationAttribute), true))
        {
            return true;
        }

        var controllerType = actionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = controllerType != null
            ? GetEffectiveMethodInfo(controllerType, methodInfo)
            : null;

        return effectiveMethod != null &&
               effectiveMethod.IsDefined(typeof(DisableValidationAttribute), true);
    }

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
