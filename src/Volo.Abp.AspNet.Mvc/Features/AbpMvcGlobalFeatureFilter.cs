using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.GlobalFeatures;

namespace Volo.Abp.AspNet.Mvc.Features;

/// <summary>
/// Enforces <see cref="RequiresGlobalFeatureAttribute"/> on MVC controllers and actions.
/// Disabled global features produce a 404 response.
/// </summary>
public class AbpMvcGlobalFeatureFilter : IAuthorizationFilter
{
    public virtual void OnAuthorization(AuthorizationContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        AbpMvcActionHelper.SetActionDescriptor(filterContext.HttpContext, filterContext.ActionDescriptor);

        var methodInfo = filterContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return;
        }

        var controllerType = filterContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpMvcActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;
        var attributes = GetAttributes(methodInfo, effectiveMethod, controllerType);

        foreach (var attribute in attributes)
        {
            if (!GlobalFeatureManager.Instance.IsEnabled(attribute.GetFeatureName()))
            {
                filterContext.Result = new HttpStatusCodeResult((int)HttpStatusCode.NotFound);
                return;
            }
        }
    }

    protected virtual RequiresGlobalFeatureAttribute[] GetAttributes(
        MethodInfo methodInfo,
        MethodInfo effectiveMethod,
        Type controllerType)
    {
        var methodAttributes = methodInfo.GetCustomAttributes(true).OfType<RequiresGlobalFeatureAttribute>();
        if (!ReferenceEquals(effectiveMethod, methodInfo))
        {
            methodAttributes = methodAttributes.Concat(
                effectiveMethod.GetCustomAttributes(true).OfType<RequiresGlobalFeatureAttribute>()
            );
        }

        return methodAttributes
            .Concat(controllerType.GetCustomAttributes(true).OfType<RequiresGlobalFeatureAttribute>())
            .Distinct()
            .ToArray();
    }
}
