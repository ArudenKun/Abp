using System;
using System.Net;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Owin.Web;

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

    public AbpMvcWebErrorHandler(
        IServiceProvider serviceProvider,
        IOptions<AbpAspNetMvcOptions> options)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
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

        // Only HTML not-found and server-error pages are handled globally. Other status codes
        // (for example 401/403) keep their existing pipeline behavior.
        if (statusCode != HttpStatusCode.NotFound && (int)statusCode < 500)
        {
            return false;
        }

        if (!httpContext.Items.Contains(AbpAspNetConsts.ExceptionLoggedItemsKey))
        {
            var logger = _serviceProvider.GetService<ILoggerFactory>()
                             ?.CreateLogger<AbpMvcWebErrorHandler>()
                         ?? NullLogger<AbpMvcWebErrorHandler>.Instance;
            logger.LogError(exception, "Unhandled exception while processing request.");
            httpContext.Items[AbpAspNetConsts.ExceptionLoggedItemsKey] = true;
        }

        var targetPath = statusCode == HttpStatusCode.NotFound
            ? _options.NotFoundPagePath
            : _options.ErrorPagePath;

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
}
