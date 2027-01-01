using System;
using System.Text;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Json;
using Volo.Abp.Threading;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Handles exceptions thrown by MVC actions. JSON/AJAX requests receive a structured JSON error
/// response. Other (HTML) requests render the configured error or not-found page when enabled.
/// </summary>
public class AbpMvcExceptionFilter : IExceptionFilter
{
    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcExceptionFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    public virtual void OnException(ExceptionContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        if (filterContext.ExceptionHandled || filterContext.IsChildAction)
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!options.EnableExceptionHandling)
        {
            return;
        }

        var actionDescriptor = AbpMvcActionHelper.GetActionDescriptor(filterContext);
        var methodInfo = actionDescriptor?.GetMethodInfoOrNull();
        var shouldHandle = AbpMvcActionHelper.ShouldReturnJson(filterContext.HttpContext, methodInfo);

        var exceptionHandlingOptions = services.GetRequiredService<IOptions<AbpExceptionHandlingOptions>>().Value;
        var errorResultFactory = services.GetRequiredService<AbpMvcErrorResultFactory>();
        var remoteServiceErrorInfo = errorResultFactory.ConvertException(filterContext.Exception);

        LogException(filterContext.Exception, remoteServiceErrorInfo, exceptionHandlingOptions, services);
        filterContext.HttpContext.Items[AbpAspNetConsts.ExceptionLoggedItemsKey] = true;

        if (!shouldHandle)
        {
            if (!options.EnableHtmlErrorPages ||
                !AbpMvcActionHelper.IsHtmlErrorPageRequest(filterContext.HttpContext))
            {
                // Non-JSON exceptions are left to the standard ASP.NET/MVC error pipeline
                // when HTML error pages are disabled or this is an API/static request.
                return;
            }

            var htmlStatusCodeFinder = services.GetRequiredService<IHttpExceptionStatusCodeFinder>();
            var htmlOwinContext = _serviceProviderAccessor.GetOwinContext(filterContext.HttpContext);
            var htmlStatusCode = htmlStatusCodeFinder.GetStatusCode(
                htmlOwinContext,
                filterContext.Exception
            );

            if (htmlStatusCode == System.Net.HttpStatusCode.Unauthorized &&
                filterContext.HttpContext.User?.Identity?.IsAuthenticated == true)
            {
                htmlStatusCode = System.Net.HttpStatusCode.Forbidden;
            }

            NotifyException(filterContext.Exception, services);

            var htmlResponse = filterContext.HttpContext.Response;
            htmlResponse.StatusCode = (int)htmlStatusCode;
            htmlResponse.TrySkipIisCustomErrors = true;
            htmlResponse.SuppressFormsAuthenticationRedirect = true;
            htmlResponse.ContentType = "text/html; charset=utf-8";

            var errorPageResultFactory = services.GetRequiredService<AbpMvcErrorPageResultFactory>();
            filterContext.Result = errorPageResultFactory.CreateErrorViewResult(
                (int)htmlStatusCode,
                remoteServiceErrorInfo,
                IsUserFriendlyException(filterContext.Exception)
            );
            filterContext.ExceptionHandled = true;
            return;
        }

        NotifyException(filterContext.Exception, services);

        var statusCodeFinder = services.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var owinContext = _serviceProviderAccessor.GetOwinContext(filterContext.HttpContext);
        var statusCode = statusCodeFinder.GetStatusCode(owinContext, filterContext.Exception);

        if (statusCode == System.Net.HttpStatusCode.Unauthorized &&
            filterContext.HttpContext.User?.Identity?.IsAuthenticated == true)
        {
            statusCode = System.Net.HttpStatusCode.Forbidden;
        }

        var response = filterContext.HttpContext.Response;
        response.StatusCode = (int)statusCode;
        response.TrySkipIisCustomErrors = true;
        response.SuppressFormsAuthenticationRedirect = true;
        response.AddHeader(AbpHttpConsts.AbpErrorFormat, "true");

        filterContext.Result = errorResultFactory.CreateJsonErrorResult(
            remoteServiceErrorInfo,
            filterContext.Exception is Volo.Abp.Authorization.AbpAuthorizationException
        );
        filterContext.ExceptionHandled = true;
    }

    protected virtual void NotifyException(Exception exception, IServiceProvider services)
    {
        var exceptionNotifier = services.GetService<IExceptionNotifier>();
        if (exceptionNotifier != null)
        {
            AsyncHelper.RunSync(() => exceptionNotifier.NotifyAsync(
                new ExceptionNotificationContext(exception, handled: true)
            ));
        }
    }

    protected virtual bool IsUserFriendlyException(Exception exception)
    {
        return exception is Volo.Abp.IUserFriendlyException ||
               exception is Volo.Abp.IBusinessException ||
               exception is IHasValidationErrors;
    }

    protected virtual void LogException(
        Exception exception,
        RemoteServiceErrorInfo remoteServiceErrorInfo,
        AbpExceptionHandlingOptions exceptionHandlingOptions,
        IServiceProvider services)
    {
        if (!exceptionHandlingOptions.ShouldLogException(exception))
        {
            return;
        }

        var logger = services.GetService<ILogger<AbpMvcExceptionFilter>>()
                     ?? NullLogger<AbpMvcExceptionFilter>.Instance;

        var builder = new StringBuilder();
        builder.AppendLine($"---------- {nameof(RemoteServiceErrorInfo)} ----------");

        var jsonSerializer = services.GetService<IJsonSerializer>();
        if (jsonSerializer != null)
        {
            builder.AppendLine(jsonSerializer.Serialize(remoteServiceErrorInfo, indented: true));
        }

        var logLevel = exception.GetLogLevel();
        logger.LogWithLevel(logLevel, builder.ToString());
        logger.LogException(exception, logLevel);
    }
}
