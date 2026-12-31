using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.Http;

namespace Volo.Abp.AspNet.Mvc.Security.AntiForgery;

/// <summary>
/// Global MVC anti-forgery filter. Mirrors legacy and modern ABP behavior: unsafe methods
/// are validated automatically by default for browser requests carrying auth or anti-forgery
/// cookies, while non-browser requests without those cookies are skipped.
/// </summary>
public class AbpMvcAntiForgeryFilter : IAuthorizationFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcAntiForgeryFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual void OnAuthorization(AuthorizationContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        var actionDescriptor = filterContext.ActionDescriptor;
        if (actionDescriptor == null)
        {
            return;
        }

        AbpMvcActionHelper.SetActionDescriptor(filterContext.HttpContext, actionDescriptor);

        var methodInfo = actionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return;
        }

        var controllerType = actionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpMvcActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;

        if (HasAttribute<DisableAbpAntiForgeryTokenValidationAttribute>(methodInfo, effectiveMethod, controllerType))
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var options = services.GetRequiredService<IOptions<AbpAntiForgeryOptions>>().Value;

        if (!options.IsEnabled)
        {
            return;
        }

        var explicitlyValidated = HasAttribute<ValidateAbpAntiForgeryTokenAttribute>(
            methodInfo,
            effectiveMethod,
            controllerType
        );

        if (!explicitlyValidated)
        {
            if (!options.AutoValidate)
            {
                return;
            }

            if (!options.AutoValidateFilter(controllerType))
            {
                return;
            }

            if (AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(
                    options,
                    filterContext.HttpContext.Request.HttpMethod
                ))
            {
                return;
            }
        }

        var request = filterContext.HttpContext.Request;
        var authorizationCookie = GetCookieValue(request, options.AuthorizationCookieName);
        var validationCookie = GetCookieValue(request, options.ValidationCookieName);

        if (!AbpAntiForgeryTokenValidator.ShouldValidateForCookies(
                options,
                !string.IsNullOrEmpty(authorizationCookie),
                !string.IsNullOrEmpty(validationCookie)
            ))
        {
            return;
        }

        var requestToken = GetRequestToken(request, options);
        if (!AbpAntiForgeryTokenValidator.IsValid(validationCookie, requestToken))
        {
            HandleInvalidToken(filterContext, methodInfo, services);
        }
    }

    protected virtual string? GetCookieValue(System.Web.HttpRequestBase request, string cookieName)
    {
        if (request == null || string.IsNullOrEmpty(cookieName))
        {
            return null;
        }

        return request.Cookies?[cookieName]?.Value;
    }

    protected virtual string? GetRequestToken(System.Web.HttpRequestBase request, AbpAntiForgeryOptions options)
    {
        if (request == null)
        {
            return null;
        }

        try
        {
            var form = request.Form;
            if (form != null)
            {
                var formToken = form[options.TokenFormFieldName];
                if (!string.IsNullOrEmpty(formToken))
                {
                    return formToken;
                }
            }
        }
        catch
        {
            // Some request kinds do not expose a readable form collection.
        }

        var headerValue = request.Headers?[options.TokenHeaderName];
        return AbpAntiForgeryTokenValidator.GetHeaderToken(headerValue);
    }

    protected virtual void HandleInvalidToken(
        AuthorizationContext filterContext,
        MethodInfo methodInfo,
        IServiceProvider services)
    {
        const string message = "Empty or invalid anti forgery token.";

        var httpContext = filterContext.HttpContext;
        httpContext.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        httpContext.Response.TrySkipIisCustomErrors = true;

        if (AbpMvcActionHelper.ShouldReturnJson(httpContext, methodInfo))
        {
            httpContext.Response.SuppressFormsAuthenticationRedirect = true;
            httpContext.Response.AddHeader(AbpHttpConsts.AbpErrorFormat, "true");

            var errorResultFactory = services.GetRequiredService<AbpMvcErrorResultFactory>();
            filterContext.Result = errorResultFactory.CreateJsonErrorResult(
                new AbpException(message),
                isAuthorization: false
            );
        }
        else
        {
            filterContext.Result = new HttpStatusCodeResult((int)HttpStatusCode.BadRequest, message);
        }
    }

    private static bool HasAttribute<TAttribute>(
        MethodInfo methodInfo,
        MethodInfo effectiveMethod,
        Type controllerType)
        where TAttribute : Attribute
    {
        if (methodInfo.IsDefined(typeof(TAttribute), true) ||
            effectiveMethod.IsDefined(typeof(TAttribute), true) ||
            controllerType.IsDefined(typeof(TAttribute), true))
        {
            return true;
        }

        return controllerType
            .GetInterfaces()
            .Any(interfaceType => interfaceType.IsDefined(typeof(TAttribute), true));
    }
}
