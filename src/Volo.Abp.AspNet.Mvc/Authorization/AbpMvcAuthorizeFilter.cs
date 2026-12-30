using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Http;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.Authorization;

/// <summary>
/// Global MVC authorization filter. Checks both legacy <see cref="AbpMvcAuthorizeAttribute"/>
/// permissions and modern <c>IAuthorizeData</c> attributes through ABP's
/// <see cref="IMethodInvocationAuthorizationService"/>.
/// </summary>
public class AbpMvcAuthorizeFilter : IAuthorizationFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcAuthorizeFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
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

        if (AbpMvcActionHelper.IsAllowAnonymous(filterContext.ActionDescriptor, methodInfo))
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!options.EnableAuthorization)
        {
            return;
        }

        var controllerType = filterContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpMvcActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;

        try
        {
            CheckLegacyPermissions(filterContext, methodInfo, effectiveMethod, services);
            CheckModernAuthorization(effectiveMethod, services);
        }
        catch (AbpAuthorizationException ex)
        {
            HandleUnauthorizedRequest(filterContext, effectiveMethod, ex, services);
        }
    }

    protected virtual void CheckLegacyPermissions(
        AuthorizationContext filterContext,
        MethodInfo methodInfo,
        MethodInfo effectiveMethod,
        IServiceProvider services)
    {
        var controllerType = filterContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var methodAttributes = methodInfo.GetCustomAttributes(true).OfType<AbpMvcAuthorizeAttribute>();
        if (!ReferenceEquals(effectiveMethod, methodInfo))
        {
            methodAttributes = methodAttributes.Concat(
                effectiveMethod.GetCustomAttributes(true).OfType<AbpMvcAuthorizeAttribute>()
            );
        }

        var attributes = methodAttributes
            .Concat(controllerType.GetCustomAttributes(true).OfType<AbpMvcAuthorizeAttribute>())
            .Distinct()
            .ToArray();

        if (attributes.Length == 0)
        {
            return;
        }

        var currentPrincipalAccessor = services.GetService<Volo.Abp.Security.Claims.ICurrentPrincipalAccessor>();
        var isAuthenticated =
            currentPrincipalAccessor?.Principal?.Identity?.IsAuthenticated ??
            filterContext.HttpContext.User?.Identity?.IsAuthenticated ??
            false;

        if (!isAuthenticated)
        {
            throw new AbpAuthorizationException(
                "Current user did not login to the application!"
            );
        }

        var permissionChecker = services.GetRequiredService<IPermissionChecker>();

        foreach (var attribute in attributes)
        {
            var permissions = attribute.Permissions ?? Array.Empty<string>();
            if (permissions.Length == 0)
            {
                continue;
            }

            if (attribute.RequireAllPermissions)
            {
                var result = AsyncHelper.RunSync(() => permissionChecker.IsGrantedAsync(permissions));
                if (!result.AllGranted)
                {
                    throw new AbpAuthorizationException(
                        $"Required permissions are not granted. All of these permissions must be granted: {string.Join(", ", permissions)}"
                    );
                }
            }
            else
            {
                var granted = permissions.Any(permission =>
                    AsyncHelper.RunSync(() => permissionChecker.IsGrantedAsync(permission)));

                if (!granted)
                {
                    throw new AbpAuthorizationException(
                        $"Required permissions are not granted. At least one of these permissions must be granted: {string.Join(", ", permissions)}"
                    );
                }
            }
        }
    }

    protected virtual void CheckModernAuthorization(MethodInfo methodInfo, IServiceProvider services)
    {
        var service = services.GetService<IMethodInvocationAuthorizationService>();
        if (service == null)
        {
            return;
        }

        AsyncHelper.RunSync(() => service.CheckAsync(new MethodInvocationAuthorizationContext(methodInfo)));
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

        // The OWIN request user may not be populated in every hosting/test scenario.
        // Fall back to the ASP.NET MVC user when deciding between 401 and 403.
        if (statusCode == HttpStatusCode.Unauthorized &&
            httpContext.User?.Identity?.IsAuthenticated == true)
        {
            statusCode = HttpStatusCode.Forbidden;
        }

        httpContext.Response.StatusCode = (int)statusCode;

        var shouldReturnJson = AbpMvcActionHelper.ShouldReturnJson(httpContext, methodInfo);
        if (shouldReturnJson)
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
