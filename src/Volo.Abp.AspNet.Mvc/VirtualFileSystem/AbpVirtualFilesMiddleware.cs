using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Owin;
using Volo.Abp;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// OWIN middleware that serves module-embedded static UI assets from ABP's virtual file system.
/// </summary>
public class AbpVirtualFilesMiddleware
{
    protected AbpVirtualFileAssetResolver AssetResolver { get; }

    protected AbpMvcVirtualFileSystemOptions Options { get; }

    public AbpVirtualFilesMiddleware(
        AbpVirtualFileAssetResolver assetResolver,
        IOptions<AbpMvcVirtualFileSystemOptions> options)
    {
        AssetResolver = assetResolver;
        Options = options.Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!Options.EnableVirtualStaticFiles ||
            !IsSupportedMethod(context.Request.Method))
        {
            await next();
            return;
        }

        var requestPath = GetRequestPath(context);
        if (!AssetResolver.TryGetAsset(requestPath, includePhysicalFiles: true, out var asset) ||
            asset == null)
        {
            await next();
            return;
        }

        SetSecurityHeaders(context.Response);
        context.Response.Headers.Set("ETag", asset.ETag);
        context.Response.Headers.Set(
            "Cache-Control",
            "public,max-age=" + (long)Options.StaticFileCacheMaxAge.TotalSeconds
        );
        context.Response.Headers.Set(
            "Last-Modified",
            asset.LastModified.ToUniversalTime().ToString("R")
        );

        if (IsNotModified(context.Request.Headers.Get("If-None-Match"), asset.ETag))
        {
            context.Response.StatusCode = 304;
            return;
        }

        context.Response.StatusCode = 200;
        context.Response.ContentType = asset.ContentType;
        context.Response.ContentLength = asset.Content.Length;

        if (!string.Equals(
                context.Request.Method,
                "HEAD",
                StringComparison.OrdinalIgnoreCase))
        {
            await context.Response.Body.WriteAsync(asset.Content, 0, asset.Content.Length);
        }
    }

    public static bool IsSupportedMethod(string? method)
    {
        return string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsNotModified(string? ifNoneMatch, string etag)
    {
        if (string.IsNullOrWhiteSpace(ifNoneMatch))
        {
            return false;
        }

        return ifNoneMatch!
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Any(value => string.Equals(value.Trim(), etag, StringComparison.OrdinalIgnoreCase));
    }

    protected virtual string GetRequestPath(IOwinContext context)
    {
        var pathBase = context.Request.PathBase.HasValue
            ? context.Request.PathBase.Value.TrimEnd('/')
            : string.Empty;
        var path = context.Request.Path.HasValue ? context.Request.Path.Value : "/";
        return pathBase + path;
    }

    protected virtual void SetSecurityHeaders(IOwinResponse response)
    {
        response.Headers.Set("X-Content-Type-Options", "nosniff");
        response.Headers.Set("X-Frame-Options", "SAMEORIGIN");
        response.Headers.Set("Referrer-Policy", "strict-origin-when-cross-origin");
        response.Headers.Set("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    }
}

public static class AbpVirtualFilesApplicationBuilderExtensions
{
    public static IAppBuilder UseAbpVirtualFiles(this IAppBuilder app)
    {
        Check.NotNull(app, nameof(app));

        var syncRoot = new object();
        AbpVirtualFilesMiddleware? middleware = TryCreateMiddleware(app);
        var triedInitialization = middleware != null;

        app.Use((context, next) =>
        {
            if (!triedInitialization)
            {
                lock (syncRoot)
                {
                    if (!triedInitialization)
                    {
                        middleware = TryCreateMiddleware(app);
                        triedInitialization = middleware != null;
                    }
                }
            }

            return middleware != null
                ? middleware.InvokeAsync(context, next)
                : next();
        });

        return app;
    }

    private static AbpVirtualFilesMiddleware? TryCreateMiddleware(IAppBuilder app)
    {
        app.Properties.TryGetValue(
            AbpOwinBootstrapper.AppBuilderPropertyKey,
            out var bootstrapperValue
        );
        var bootstrapper =
            bootstrapperValue as AbpOwinBootstrapper ?? AbpOwinBootstrapper.Current;
        if (bootstrapper == null || !bootstrapper.IsInitialized)
        {
            return null;
        }

        return bootstrapper.ServiceProvider.GetRequiredService<AbpVirtualFilesMiddleware>();
    }
}
