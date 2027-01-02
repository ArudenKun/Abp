using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Volo.Abp.DynamicProxy;

namespace Volo.Abp.AspNet.Cache.Method;

internal static class AutoCacheAttributeHelper
{
    public static List<CacheAttribute> GetCacheAttributes(Type implementationType)
    {
        var result = new List<CacheAttribute>();
        if (implementationType == null)
        {
            return result;
        }

        foreach (var method in implementationType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            var attribute = method.GetCustomAttribute<CacheAttribute>(inherit: true);
            if (attribute != null)
            {
                result.Add(attribute);
            }
        }

        foreach (var interfaceType in implementationType.GetInterfaces())
        {
            foreach (var method in interfaceType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                var attribute = method.GetCustomAttribute<CacheAttribute>(inherit: true);
                if (attribute != null)
                {
                    result.Add(attribute);
                }
            }
        }

        return result;
    }

    public static CacheAttribute? GetCacheAttribute(MethodInfo method, object? target)
    {
        if (method == null)
        {
            return null;
        }

        var attribute = method.GetCustomAttribute<CacheAttribute>(inherit: true);
        if (attribute != null)
        {
            return attribute;
        }

        var targetType = target != null
            ? ProxyHelper.GetUnProxiedType(target)
            : method.DeclaringType;
        if (targetType == null)
        {
            return null;
        }

        if (targetType != method.DeclaringType)
        {
            var targetMethod = FindMethod(targetType, method);
            if (targetMethod != null)
            {
                attribute = targetMethod.GetCustomAttribute<CacheAttribute>(inherit: true);
                if (attribute != null)
                {
                    return attribute;
                }
            }
        }

        foreach (var interfaceType in targetType.GetInterfaces())
        {
            var interfaceMethod = FindMethod(interfaceType, method);
            if (interfaceMethod == null)
            {
                continue;
            }

            attribute = interfaceMethod.GetCustomAttribute<CacheAttribute>(inherit: true);
            if (attribute != null)
            {
                return attribute;
            }
        }

        return null;
    }

    public static bool IsParameterKeyIgnored(
        MethodInfo method,
        MethodInfo declaredMethod,
        Type callerType,
        int parameterIndex
    )
    {
        if (
            HasParameterKeyIgnore(method, parameterIndex)
            || HasParameterKeyIgnore(declaredMethod, parameterIndex)
        )
        {
            return true;
        }

        if (callerType == null)
        {
            return false;
        }

        foreach (var interfaceType in callerType.GetInterfaces())
        {
            var interfaceMethod =
                FindMethod(interfaceType, declaredMethod) ?? FindMethod(interfaceType, method);
            if (
                interfaceMethod != null
                && HasParameterKeyIgnore(interfaceMethod, parameterIndex)
            )
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasParameterKeyIgnore(MethodInfo method, int parameterIndex)
    {
        var parameters = method.GetParameters();
        if (parameterIndex < 0 || parameterIndex >= parameters.Length)
        {
            return false;
        }

        return parameters[parameterIndex].GetCustomAttribute<AutoCacheKeyIgnoreAttribute>(
                inherit: true
            ) != null;
    }

    public static MethodInfo ResolveMethod(MethodInfo method, Type? targetType)
    {
        if (method == null)
        {
            throw new ArgumentNullException(nameof(method));
        }

        if (targetType == null || targetType == method.DeclaringType)
        {
            return method;
        }

        return FindMethod(targetType, method) ?? method;
    }

    internal static MethodInfo? FindMethod(Type type, MethodInfo reference)
    {
        return type
            .GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            )
            .FirstOrDefault(candidate => HasSameSignature(candidate, reference));
    }

    private static bool HasSameSignature(MethodInfo left, MethodInfo right)
    {
        if (
            !string.Equals(left.Name, right.Name, StringComparison.Ordinal)
            || left.GetGenericArguments().Length != right.GetGenericArguments().Length
        )
        {
            return false;
        }

        var leftParameters = left.GetParameters();
        var rightParameters = right.GetParameters();
        if (leftParameters.Length != rightParameters.Length)
        {
            return false;
        }

        for (var i = 0; i < leftParameters.Length; i++)
        {
            var leftType = leftParameters[i].ParameterType;
            var rightType = rightParameters[i].ParameterType;
            if (leftType == rightType)
            {
                continue;
            }

            if (leftType.IsGenericParameter || rightType.IsGenericParameter)
            {
                if (!string.Equals(leftType.Name, rightType.Name, StringComparison.Ordinal))
                {
                    return false;
                }
            }
            else if (
                !string.Equals(
                    leftType.FullName ?? leftType.Name,
                    rightType.FullName ?? rightType.Name,
                    StringComparison.Ordinal
                )
            )
            {
                return false;
            }
        }

        return true;
    }
}
