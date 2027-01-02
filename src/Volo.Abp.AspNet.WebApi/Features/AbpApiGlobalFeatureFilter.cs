using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.GlobalFeatures;

namespace Volo.Abp.AspNet.WebApi.Features;

/// <summary>
/// Enforces <see cref="RequiresGlobalFeatureAttribute"/> on Web API controllers and actions.
/// Disabled global features produce a 404 response.
/// </summary>
public class AbpApiGlobalFeatureFilter : IAuthorizationFilter
{
    public bool AllowMultiple => false;

    public virtual Task<System.Net.Http.HttpResponseMessage> ExecuteAuthorizationFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<System.Net.Http.HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo != null)
        {
            var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
            var effectiveMethod = AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;
            var attributes = GetAttributes(methodInfo, effectiveMethod, controllerType);

            foreach (var attribute in attributes)
            {
                if (!GlobalFeatureManager.Instance.IsEnabled(attribute.GetFeatureName()))
                {
                    return Task.FromResult(
                        actionContext.Request.CreateResponse(HttpStatusCode.NotFound)
                    );
                }
            }
        }

        return continuation();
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
