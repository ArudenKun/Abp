using System;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.Tracing;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Reads or creates the request correlation ID, exposes it through
/// <see cref="ICorrelationIdProvider"/> and optionally writes it to the response header.
/// Mirrors modern ABP's <c>AbpCorrelationIdMiddleware</c>.
/// </summary>
public class AbpOwinCorrelationIdMiddleware
{
    private readonly AbpCorrelationIdOptions _options;
    private readonly AbpAspNetOwinOptions _owinOptions;
    private readonly ICorrelationIdProvider _correlationIdProvider;
    private readonly ILogger<AbpOwinCorrelationIdMiddleware> _logger;

    public AbpOwinCorrelationIdMiddleware(
        IOptions<AbpCorrelationIdOptions> options,
        IOptions<AbpAspNetOwinOptions> owinOptions,
        ICorrelationIdProvider correlationIdProvider,
        ILogger<AbpOwinCorrelationIdMiddleware> logger)
    {
        _options = Check.NotNull(options, nameof(options)).Value;
        _owinOptions = Check.NotNull(owinOptions, nameof(owinOptions)).Value;
        _correlationIdProvider = Check.NotNull(
            correlationIdProvider,
            nameof(correlationIdProvider)
        );
        _logger = Check.NotNull(logger, nameof(logger));
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_owinOptions.EnableCorrelationId)
        {
            await next();
            return;
        }

        var correlationId = GetCorrelationIdFromRequest(context);
        using (_correlationIdProvider.Change(correlationId))
        {
            CheckAndSetCorrelationIdOnResponse(context, _options, correlationId);
            await next();
        }
    }

    protected virtual string? GetCorrelationIdFromRequest(IOwinContext context)
    {
        var correlationId = context.Request.Headers.Get(_options.HttpHeaderName);
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
            context.Request.Headers.Set(_options.HttpHeaderName, correlationId);
        }

        return correlationId;
    }

    protected virtual void CheckAndSetCorrelationIdOnResponse(
        IOwinContext context,
        AbpCorrelationIdOptions options,
        string? correlationId)
    {
        if (!options.SetResponseHeader || string.IsNullOrWhiteSpace(correlationId))
        {
            return;
        }

        if (context.Environment.ContainsKey("server.OnSendingHeaders"))
        {
            context.Response.OnSendingHeaders(
                state =>
                {
                    var owinContext = (IOwinContext)state!;
                    TrySetCorrelationIdHeader(owinContext, options, correlationId);
                },
                context
            );
            return;
        }

        TrySetCorrelationIdHeader(context, options, correlationId);
    }

    protected virtual void TrySetCorrelationIdHeader(
        IOwinContext context,
        AbpCorrelationIdOptions options,
        string? correlationId)
    {
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            return;
        }

        try
        {
            if (HttpContext.Current?.Response?.HeadersWritten == true)
            {
                _logger.LogDebug(
                    "Correlation ID response header '{HeaderName}' was not set because the response headers were already sent.",
                    options.HttpHeaderName
                );
                return;
            }

            if (!context.Response.Headers.ContainsKey(options.HttpHeaderName))
            {
                context.Response.Headers.Set(options.HttpHeaderName, correlationId);
            }
        }
        catch (HttpException exception)
        {
            _logger.LogWarning(
                exception,
                "Correlation ID response header '{HeaderName}' was not set because the response headers were already sent.",
                options.HttpHeaderName
            );
        }
        catch (ObjectDisposedException exception)
        {
            _logger.LogDebug(
                exception,
                "Correlation ID response header '{HeaderName}' was not set because the response is already completed.",
                options.HttpHeaderName
            );
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(
                exception,
                "Correlation ID response header '{HeaderName}' was not set because the response headers could not be modified.",
                options.HttpHeaderName
            );
        }
    }
}
