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
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.AspNet.WebApi.Extensions;

namespace Volo.Abp.AspNet.WebApi.Security.AntiForgery;

/// <summary>
/// Global Web API 2 anti-forgery filter mirroring legacy and modern ABP behavior.
/// </summary>
public class AbpApiAntiForgeryFilter : IAuthorizationFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiAntiForgeryFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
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

        var actionDescriptor = actionContext.ActionDescriptor;
        var methodInfo = actionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return await continuation();
        }

        var controllerType = actionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo;

        if (HasAttribute<DisableAbpAntiForgeryTokenValidationAttribute>(methodInfo, effectiveMethod, controllerType))
        {
            return await continuation();
        }

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext.Request);
        var options = services.GetRequiredService<IOptions<AbpAntiForgeryOptions>>().Value;

        if (!options.IsEnabled)
        {
            return await continuation();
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
                return await continuation();
            }

            if (!options.AutoValidateFilter(controllerType))
            {
                return await continuation();
            }

            if (AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(
                    options,
                    actionContext.Request.Method.Method
                ))
            {
                return await continuation();
            }
        }

        var authorizationCookie = GetCookieValue(actionContext, options.AuthorizationCookieName);
        var validationCookie = GetCookieValue(actionContext, options.ValidationCookieName);

        if (!AbpAntiForgeryTokenValidator.ShouldValidateForCookies(
                options,
                !string.IsNullOrEmpty(authorizationCookie),
                !string.IsNullOrEmpty(validationCookie)
            ))
        {
            return await continuation();
        }

        var requestToken = GetRequestToken(actionContext.Request, options);
        if (!AbpAntiForgeryTokenValidator.IsValid(validationCookie, requestToken))
        {
            return CreateErrorResponse();
        }

        return await continuation();
    }

    protected virtual string? GetCookieValue(HttpActionContext actionContext, string cookieName)
    {
        if (string.IsNullOrEmpty(cookieName))
        {
            return null;
        }

        var owinContext = _serviceProviderAccessor.GetOwinContext(actionContext.Request);
        var owinCookie = owinContext?.Request.Cookies[cookieName];
        if (!string.IsNullOrEmpty(owinCookie))
        {
            return owinCookie;
        }

        if (actionContext.Request.Headers.TryGetValues("Cookie", out var cookieHeaders))
        {
            foreach (var cookieHeader in cookieHeaders)
            {
                foreach (var part in cookieHeader.Split(';'))
                {
                    var separatorIndex = part.IndexOf('=');
                    if (separatorIndex <= 0)
                    {
                        continue;
                    }

                    var name = part.Substring(0, separatorIndex).Trim();
                    if (!string.Equals(name, cookieName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var value = part.Substring(separatorIndex + 1).Trim().Trim('"');
                    return Uri.UnescapeDataString(value);
                }
            }
        }

        return null;
    }

    protected virtual string? GetRequestToken(HttpRequestMessage request, AbpAntiForgeryOptions options)
    {
        if (request == null)
        {
            return null;
        }

        if (request.Headers.TryGetValues(options.TokenHeaderName, out var headerValues))
        {
            return AbpAntiForgeryTokenValidator.GetHeaderToken(string.Join(",", headerValues));
        }

        return null;
    }

    protected virtual HttpResponseMessage CreateErrorResponse()
    {
        const string message = "Empty or invalid anti forgery token.";
        return new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            ReasonPhrase = message
        };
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
