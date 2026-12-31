using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// Applies security headers, optional HTTPS redirection and HSTS to OWIN requests.
/// </summary>
public class AbpOwinSecurityMiddleware
{
    private readonly AbpAspNetSecurityOptions _options;

    public AbpOwinSecurityMiddleware(IOptions<AbpAspNetSecurityOptions> options)
    {
        _options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_options.EnableSecurityHeaders &&
            !_options.EnableHsts &&
            !_options.EnableHttpsRedirection)
        {
            await next();
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        var isIgnoredPath = _options.IgnoredPaths.Any(url =>
            !string.IsNullOrEmpty(url) &&
            path.StartsWith(url, StringComparison.OrdinalIgnoreCase)
        );

        if (isIgnoredPath)
        {
            await next();
            return;
        }

        var isHttps = context.Request.IsSecure;

        if (!isHttps && _options.TrustForwardedProtoHeader)
        {
            var forwardedProto = context.Request.Headers.Get("X-Forwarded-Proto");
            isHttps = string.Equals(forwardedProto, "https", StringComparison.OrdinalIgnoreCase);
        }

        if (_options.EnableSecurityHeaders)
        {
            SetSecurityHeaders(context.Response);
        }

        if (_options.EnableHsts && isHttps)
        {
            var hsts = "max-age=" + _options.HstsMaxAgeSeconds;
            if (_options.HstsIncludeSubDomains)
            {
                hsts += "; includeSubDomains";
            }

            if (_options.HstsPreload)
            {
                hsts += "; preload";
            }

            context.Response.Headers.Set("Strict-Transport-Security", hsts);
        }

        if (_options.EnableHttpsRedirection && !isHttps)
        {
            var uri = context.Request.Uri;
            if (uri != null && uri.IsAbsoluteUri)
            {
                var builder = new UriBuilder(uri)
                {
                    Scheme = Uri.UriSchemeHttps,
                    Port = _options.HttpsPort ?? 443
                };

                context.Response.StatusCode = 307;
                context.Response.Headers.Set("Location", builder.Uri.ToString());
                return;
            }
        }

        await next();
    }

    protected virtual void SetSecurityHeaders(IOwinResponse response)
    {
        if (!string.IsNullOrWhiteSpace(_options.XContentTypeOptions))
        {
            response.Headers.Set("X-Content-Type-Options", _options.XContentTypeOptions);
        }

        if (!string.IsNullOrWhiteSpace(_options.XFrameOptions))
        {
            response.Headers.Set("X-Frame-Options", _options.XFrameOptions);
        }

        if (!string.IsNullOrWhiteSpace(_options.ReferrerPolicy))
        {
            response.Headers.Set("Referrer-Policy", _options.ReferrerPolicy);
        }

        if (!string.IsNullOrWhiteSpace(_options.PermissionsPolicy))
        {
            response.Headers.Set("Permissions-Policy", _options.PermissionsPolicy);
        }

        if (_options.EnableContentSecurityPolicy &&
            !string.IsNullOrWhiteSpace(_options.ContentSecurityPolicy))
        {
            response.Headers.Set("Content-Security-Policy", _options.ContentSecurityPolicy);
        }
    }
}
