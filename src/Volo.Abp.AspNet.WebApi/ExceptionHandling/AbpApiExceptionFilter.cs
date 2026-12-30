using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Authorization;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Json;

namespace Volo.Abp.AspNet.WebApi.ExceptionHandling;

/// <summary>
/// Global Web API 2 exception filter that logs, notifies, and formats exceptions as
/// <see cref="RemoteServiceErrorResponse"/> (or <see cref="Models.AjaxResponse"/> in legacy mode).
/// </summary>
public class AbpApiExceptionFilter : ExceptionFilterAttribute
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public AbpApiExceptionFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public override async Task OnExceptionAsync(
        HttpActionExecutedContext actionExecutedContext,
        CancellationToken cancellationToken)
    {
        Check.NotNull(actionExecutedContext, nameof(actionExecutedContext));

        if (actionExecutedContext.Exception == null)
        {
            return;
        }

        var request = actionExecutedContext.Request;
        var services = _serviceProviderAccessor.GetServiceProvider(request);
        var options = services.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        if (!options.EnableExceptionHandling)
        {
            return;
        }

        var exception = actionExecutedContext.Exception;
        var exceptionHandlingOptions = services.GetRequiredService<IOptions<AbpExceptionHandlingOptions>>().Value;
        var errorResultFactory = services.GetRequiredService<AbpApiErrorResultFactory>();
        var remoteServiceErrorInfo = errorResultFactory.ConvertException(exception);

        LogException(exception, remoteServiceErrorInfo, exceptionHandlingOptions, services);

        var exceptionNotifier = services.GetService<IExceptionNotifier>();
        if (exceptionNotifier != null)
        {
            await exceptionNotifier.NotifyAsync(
                new ExceptionNotificationContext(exception, handled: true)
            );
        }

        var statusCodeFinder = services.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var owinContext = _serviceProviderAccessor.GetOwinContext(request);
        var statusCode = statusCodeFinder.GetStatusCode(owinContext, exception);

        var isAuthenticated =
            owinContext?.Authentication?.User?.Identity?.IsAuthenticated == true ||
            actionExecutedContext.ActionContext?.RequestContext?.Principal?.Identity?.IsAuthenticated == true;

        if (statusCode == HttpStatusCode.Unauthorized && isAuthenticated)
        {
            statusCode = HttpStatusCode.Forbidden;
        }

        actionExecutedContext.Response = errorResultFactory.CreateErrorResponse(
            request,
            statusCode,
            remoteServiceErrorInfo,
            exception is AbpAuthorizationException
        );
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

        var logger = services.GetService<ILogger<AbpApiExceptionFilter>>()
                     ?? NullLogger<AbpApiExceptionFilter>.Instance;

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
