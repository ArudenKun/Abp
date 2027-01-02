using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Features;
using Volo.Abp.Http;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.Features;

/// <summary>
/// Enforces <see cref="RequiresFeatureAttribute"/> on MVC controllers and actions.
/// </summary>
public class AbpMvcFeatureFilter : IAuthorizationFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcFeatureFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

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
        if (attributes.Length == 0)
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var featureChecker = services.GetService<IFeatureChecker>();
        if (featureChecker == null)
        {
            return;
        }

        try
        {
            foreach (var attribute in attributes)
            {
                AsyncHelper.RunSync(() =>
                    featureChecker.CheckEnabledAsync(attribute.RequiresAll, attribute.Features)
                );
            }
        }
        catch (AbpAuthorizationException exception)
        {
            HandleUnauthorizedRequest(filterContext, effectiveMethod, exception, services);
        }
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

    protected virtual void HandleUnauthorizedRequest(
        AuthorizationContext filterContext,
        MethodInfo methodInfo,
        AbpAuthorizationException exception,
        IServiceProvider services)
    {
        var httpContext = filterContext.HttpContext;
        var owinContext = _serviceProviderAccessor.GetOwinContext(httpContext);

        var statusCodeFinder = services.GetService<IHttpExceptionStatusCodeFinder>();
        var statusCode = statusCodeFinder?.GetStatusCode(owinContext, exception)
                         ?? (httpContext.User?.Identity?.IsAuthenticated == true
                             ? HttpStatusCode.Forbidden
                             : HttpStatusCode.Unauthorized);

        if (statusCode == HttpStatusCode.Unauthorized &&
            httpContext.User?.Identity?.IsAuthenticated == true)
        {
            statusCode = HttpStatusCode.Forbidden;
        }

        httpContext.Response.StatusCode = (int)statusCode;

        if (AbpMvcActionHelper.ShouldReturnJson(httpContext, methodInfo))
        {
            httpContext.Response.SuppressFormsAuthenticationRedirect = true;
            httpContext.Response.TrySkipIisCustomErrors = true;
            httpContext.Response.AddHeader(AbpHttpConsts.AbpErrorFormat, "true");

            var errorResultFactory = services.GetRequiredService<AbpMvcErrorResultFactory>();
            filterContext.Result = errorResultFactory.CreateJsonErrorResult(exception, isAuthorization: true);
        }
        else
        {
            filterContext.Result = new HttpStatusCodeResult((int)statusCode, exception.Message);
        }
    }
}
