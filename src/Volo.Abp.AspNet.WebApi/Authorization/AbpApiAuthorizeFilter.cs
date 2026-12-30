using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.ExceptionHandling;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.AspNet.WebApi.Authorization;

/// <summary>
/// Global Web API 2 authorization filter. Checks both <see cref="AbpApiAuthorizeAttribute"/>
/// permissions and modern <c>IAuthorizeData</c> attributes via <see cref="IMethodInvocationAuthorizationService"/>.
/// </summary>
public class AbpApiAuthorizeFilter : IAuthorizationFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiAuthorizeFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual async Task<HttpResponseMessage> ExecuteAuthorizationFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null ||
            AbpWebApiActionHelper.IsAllowAnonymous(actionContext.ActionDescriptor, methodInfo))
        {
            return await continuation();
        }

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        if (!options.EnableAuthorization)
        {
            return await continuation();
        }

        var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;

        try
        {
            await CheckLegacyPermissionsAsync(actionContext, methodInfo, effectiveMethod, services);
            await CheckModernAuthorizationAsync(effectiveMethod, services);
        }
        catch (AbpAuthorizationException ex)
        {
            return CreateUnauthorizedResponse(actionContext, ex, services);
        }

        return await continuation();
    }

    protected virtual async Task CheckLegacyPermissionsAsync(
        HttpActionContext actionContext,
        MethodInfo methodInfo,
        MethodInfo effectiveMethod,
        IServiceProvider services)
    {
        var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var methodAttributes = methodInfo.GetCustomAttributes(true).OfType<AbpApiAuthorizeAttribute>();
        if (!ReferenceEquals(effectiveMethod, methodInfo))
        {
            methodAttributes = methodAttributes.Concat(
                effectiveMethod.GetCustomAttributes(true).OfType<AbpApiAuthorizeAttribute>()
            );
        }

        var attributes = methodAttributes
            .Concat(controllerType.GetCustomAttributes(true).OfType<AbpApiAuthorizeAttribute>())
            .Distinct()
            .ToArray();

        if (attributes.Length == 0)
        {
            return;
        }

        var currentPrincipalAccessor = services.GetService<ICurrentPrincipalAccessor>();
        var isAuthenticated =
            currentPrincipalAccessor?.Principal?.Identity?.IsAuthenticated ??
            actionContext.RequestContext?.Principal?.Identity?.IsAuthenticated ??
            false;

        if (!isAuthenticated)
        {
            throw new AbpAuthorizationException("Current user did not login to the application!");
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
                var result = await permissionChecker.IsGrantedAsync(permissions);
                if (!result.AllGranted)
                {
                    throw new AbpAuthorizationException(
                        $"Required permissions are not granted. All of these permissions must be granted: {string.Join(", ", permissions)}"
                    );
                }
            }
            else
            {
                var granted = false;
                foreach (var permission in permissions)
                {
                    if (await permissionChecker.IsGrantedAsync(permission))
                    {
                        granted = true;
                        break;
                    }
                }

                if (!granted)
                {
                    throw new AbpAuthorizationException(
                        $"Required permissions are not granted. At least one of these permissions must be granted: {string.Join(", ", permissions)}"
                    );
                }
            }
        }
    }

    protected virtual async Task CheckModernAuthorizationAsync(MethodInfo methodInfo, IServiceProvider services)
    {
        var service = services.GetService<IMethodInvocationAuthorizationService>();
        if (service == null)
        {
            return;
        }

        await service.CheckAsync(new MethodInvocationAuthorizationContext(methodInfo));
    }

    protected virtual HttpResponseMessage CreateUnauthorizedResponse(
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
