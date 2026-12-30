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

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Handles exceptions thrown by MVC actions that return JSON or are invoked as AJAX / JSON requests.
/// Non-JSON exceptions are left to the standard ASP.NET/MVC error pipeline.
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

        if (!shouldHandle)
        {
            // Non-JSON exceptions are left to the standard ASP.NET/MVC error pipeline.
            return;
        }

        var exceptionNotifier = services.GetService<IExceptionNotifier>();
        if (exceptionNotifier != null)
        {
            AsyncHelper.RunSync(() => exceptionNotifier.NotifyAsync(
                new ExceptionNotificationContext(filterContext.Exception, handled: true)
            ));
        }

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
