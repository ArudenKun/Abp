using System;
using System.Net;
using System.Text;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Owin.Web;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Json;
using Volo.Abp.Threading;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Global HTML fallback for unhandled exceptions that bypass MVC action filters, such as
/// missing controllers/actions or exceptions thrown outside the MVC action pipeline.
/// Transfers the request internally to the application's Error controller while preserving
/// the original HTTP status code.
/// </summary>
public class AbpMvcWebErrorHandler : IAbpWebErrorHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly AbpAspNetMvcOptions _options;
    private readonly AbpErrorPageOptions _errorPageOptions;

    public AbpMvcWebErrorHandler(
        IServiceProvider serviceProvider,
        IOptions<AbpAspNetMvcOptions> options,
        IOptions<AbpErrorPageOptions> errorPageOptions)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
        _errorPageOptions = errorPageOptions.Value;
    }

    public virtual bool TryHandle(HttpContextBase httpContext, Exception exception)
    {
        if (httpContext == null || exception == null)
        {
            return false;
        }

        Check.NotNull(httpContext, nameof(httpContext));

        if (!_options.EnableExceptionHandling ||
            !_options.EnableHtmlErrorPages ||
            httpContext.Items.Contains(AbpAspNetConsts.ErrorPageTransferItemsKey) ||
            !AbpMvcActionHelper.IsHtmlErrorPageRequest(httpContext) ||
            httpContext.Response.HeadersWritten)
        {
            return false;
        }

        var statusCodeFinder = _serviceProvider.GetService<IHttpExceptionStatusCodeFinder>();
        var statusCode = statusCodeFinder?.GetStatusCode(null, exception)
                         ?? HttpStatusCode.InternalServerError;

        // Handle HTML not-found, server-error and explicitly mapped status pages globally.
        // Other status codes (for example 401/403 without a mapping) keep existing behavior.
        var isMappedStatus = _errorPageOptions.GetErrorViewUrl((int)statusCode) != null;
        if (statusCode != HttpStatusCode.NotFound &&
            (int)statusCode < 500 &&
            !isMappedStatus)
        {
            return false;
        }

        if (!httpContext.Items.Contains(AbpAspNetConsts.ExceptionLoggedItemsKey))
        {
            HandleExceptionLoggingAndNotification(exception);
            httpContext.Items[AbpAspNetConsts.ExceptionLoggedItemsKey] = true;
        }

        var statusCodeValue = (int)statusCode;
        var hasCustomView = _errorPageOptions.GetErrorViewUrl(statusCodeValue) != null;
        string targetPath;
        if (statusCode == HttpStatusCode.NotFound && !hasCustomView)
        {
            targetPath = _options.NotFoundPagePath;
        }
        else
        {
            var separator = _options.ErrorPagePath.Contains("?") ? "&" : "?";
            targetPath = _options.ErrorPagePath +
                         separator +
                         "httpStatusCode=" +
                         statusCodeValue.ToString();
        }

        try
        {
            httpContext.Items[AbpAspNetConsts.ErrorPageTransferItemsKey] = true;

            httpContext.Server.ClearError();
            httpContext.Response.Clear();
            httpContext.Response.StatusCode = (int)statusCode;
            httpContext.Response.TrySkipIisCustomErrors = true;
            httpContext.Response.SuppressFormsAuthenticationRedirect = true;
            httpContext.Server.TransferRequest(targetPath, preserveForm: false);
            return true;
        }
        catch (Exception transferException)
        {
            var logger = _serviceProvider.GetService<ILoggerFactory>()
                             ?.CreateLogger<AbpMvcWebErrorHandler>()
                         ?? NullLogger<AbpMvcWebErrorHandler>.Instance;
            logger.LogError(
                transferException,
                "Failed to transfer the request to the configured error page '{ErrorPage}'.",
                targetPath
            );

            httpContext.Response.StatusCode = (int)statusCode;
            httpContext.Response.TrySkipIisCustomErrors = true;
            return true;
        }
    }

    protected virtual void HandleExceptionLoggingAndNotification(Exception exception)
    {
        var exceptionHandlingOptions = _serviceProvider
            .GetService<IOptions<AbpExceptionHandlingOptions>>()
            ?.Value;
        var errorResultFactory = _serviceProvider.GetService<AbpMvcErrorResultFactory>();
        var remoteServiceErrorInfo = errorResultFactory?.ConvertException(exception);

        if (exceptionHandlingOptions == null ||
            exceptionHandlingOptions.ShouldLogException(exception))
        {
            LogException(exception, remoteServiceErrorInfo, exceptionHandlingOptions);
        }

        var exceptionNotifier = _serviceProvider.GetService<IExceptionNotifier>();
        if (exceptionNotifier != null)
        {
            AsyncHelper.RunSync(() => exceptionNotifier.NotifyAsync(
                new ExceptionNotificationContext(exception, handled: true)
            ));
        }
    }

    protected virtual void LogException(
        Exception exception,
        RemoteServiceErrorInfo? remoteServiceErrorInfo,
        AbpExceptionHandlingOptions? exceptionHandlingOptions)
    {
        var logger = _serviceProvider.GetService<ILogger<AbpMvcWebErrorHandler>>()
                     ?? _serviceProvider.GetService<ILoggerFactory>()
                         ?.CreateLogger<AbpMvcWebErrorHandler>()
                     ?? NullLogger<AbpMvcWebErrorHandler>.Instance;

        if (remoteServiceErrorInfo != null)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"---------- {nameof(RemoteServiceErrorInfo)} ----------");
            var jsonSerializer = _serviceProvider.GetService<IJsonSerializer>();
            if (jsonSerializer != null)
            {
                builder.AppendLine(jsonSerializer.Serialize(remoteServiceErrorInfo, indented: true));
            }

            var logLevel = exception.GetLogLevel();
            logger.LogWithLevel(logLevel, builder.ToString());
            logger.LogException(exception, logLevel);
            return;
        }

        logger.LogError(exception, "Unhandled exception while processing request.");
    }
}
