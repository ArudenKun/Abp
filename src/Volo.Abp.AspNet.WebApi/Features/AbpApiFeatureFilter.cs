using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Features;

namespace Volo.Abp.AspNet.WebApi.Features;

/// <summary>
/// Enforces <see cref="RequiresFeatureAttribute"/> on Web API controllers and actions.
/// </summary>
public class AbpApiFeatureFilter : IAuthorizationFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiFeatureFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual async Task<System.Net.Http.HttpResponseMessage> ExecuteAuthorizationFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<System.Net.Http.HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return await continuation();
        }

        var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;
        var attributes = GetAttributes(methodInfo, effectiveMethod, controllerType);
        if (attributes.Length == 0)
        {
            return await continuation();
        }

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext);
        var featureChecker = services.GetService<IFeatureChecker>();
        if (featureChecker == null)
        {
            return await continuation();
        }

        try
        {
            foreach (var attribute in attributes)
            {
                await featureChecker.CheckEnabledAsync(attribute.RequiresAll, attribute.Features);
            }
        }
        catch (AbpAuthorizationException exception)
        {
            return CreateUnauthorizedResponse(actionContext, exception, services);
        }

        return await continuation();
    }

    protected virtual RequiresFeatureAttribute[] GetAttributes(
        MethodInfo methodInfo,
        MethodInfo effectiveMethod,
        Type controllerType)
    {
        var methodAttributes = methodInfo.GetCustomAttributes(true).OfType<RequiresFeatureAttribute>();
        if (!ReferenceEquals(effectiveMethod, methodInfo))
        {
            methodAttributes = methodAttributes.Concat(
                effectiveMethod.GetCustomAttributes(true).OfType<RequiresFeatureAttribute>()
            );
        }

        return methodAttributes
            .Concat(controllerType.GetCustomAttributes(true).OfType<RequiresFeatureAttribute>())
            .Distinct()
            .ToArray();
    }

    protected virtual System.Net.Http.HttpResponseMessage CreateUnauthorizedResponse(
        HttpActionContext actionContext,
        AbpAuthorizationException exception,
        IServiceProvider services)
    {
        var owinContext = _serviceProviderAccessor.GetOwinContext(actionContext.Request);
        var statusCodeFinder = services.GetService<IHttpExceptionStatusCodeFinder>();
        var statusCode = statusCodeFinder?.GetStatusCode(owinContext, exception)
                         ?? (actionContext.RequestContext?.Principal?.Identity?.IsAuthenticated == true
                             ? HttpStatusCode.Forbidden
                             : HttpStatusCode.Unauthorized);

        if (statusCode == HttpStatusCode.Unauthorized &&
            actionContext.RequestContext?.Principal?.Identity?.IsAuthenticated == true)
        {
            statusCode = HttpStatusCode.Forbidden;
        }

        var errorResultFactory = services.GetRequiredService<AbpApiErrorResultFactory>();
        return errorResultFactory.CreateErrorResponse(
            actionContext.Request,
            statusCode,
            exception,
            isAuthorization: true
        );
    }
}
