using System.Reflection;
using System.Web.Mvc;
using System.Web.Mvc.Async;

namespace Volo.Abp.AspNet.Mvc.Extensions;

/// <summary>
/// Helpers for classic ASP.NET MVC 5 action descriptors.
/// </summary>
public static class ActionDescriptorExtensions
{
    /// <summary>
    /// Gets the reflected <see cref="MethodInfo"/> for the action, or <c>null</c> if the
    /// action descriptor is not a reflected / async action descriptor.
    /// </summary>
    public static MethodInfo? GetMethodInfoOrNull(this ActionDescriptor actionDescriptor)
    {
        Check.NotNull(actionDescriptor, nameof(actionDescriptor));

        if (actionDescriptor is ReflectedActionDescriptor reflectedActionDescriptor)
        {
            return reflectedActionDescriptor.MethodInfo;
        }

        if (actionDescriptor is ReflectedAsyncActionDescriptor reflectedAsyncActionDescriptor)
        {
            return reflectedAsyncActionDescriptor.MethodInfo;
        }

        if (actionDescriptor is TaskAsyncActionDescriptor taskAsyncActionDescriptor)
        {
            return taskAsyncActionDescriptor.MethodInfo;
        }

        return null;
    }
}
