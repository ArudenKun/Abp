using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Owin;
using Volo.Abp;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.UI.Bundling;

/// <summary>
/// Serves generated bundle files from <see cref="IBundleStore"/> at the configured bundle folder.
/// </summary>
public class AbpBundleMiddleware
{
    private readonly IBundleStore _bundleStore;
    private readonly string _bundlePrefix;

    public AbpBundleMiddleware(IBundleStore bundleStore, IOptions<AbpBundlingOptions> options)
    {
        _bundleStore = bundleStore;
        _bundlePrefix = "/" + options.Value.BundleFolderName.Trim('/') + "/";
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!IsBundleRequest(context))
        {
            await next();
            return;
        }

        var path = context.Request.Path.Value ?? string.Empty;
        if (!_bundleStore.TryGet(path, out var content) || content == null)
        {
            await next();
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(content);
        var etag = "\"" + ComputeHash(bytes) + "\"";
        context.Response.Headers.Set("ETag", etag);
        context.Response.Headers.Set("Cache-Control", "public,max-age=31536000");

        var ifNoneMatch = context.Request.Headers.Get("If-None-Match");
        if (string.Equals(ifNoneMatch, etag, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 304;
            return;
        }

        context.Response.StatusCode = 200;
        context.Response.ContentType = path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            ? "text/css; charset=utf-8"
            : "application/javascript; charset=utf-8";
        context.Response.ContentLength = bytes.Length;

        if (!string.Equals(context.Request.Method, "HEAD", StringComparison.OrdinalIgnoreCase))
        {
            await context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
        }
    }

    private bool IsBundleRequest(IOwinContext context)
    {
        if (!string.Equals(context.Request.Method, "GET", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(context.Request.Method, "HEAD", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return (context.Request.Path.Value ?? string.Empty)
            .StartsWith(_bundlePrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static string ComputeHash(byte[] bytes)
    {
        using var sha1 = SHA1.Create();
        return BitConverter.ToString(sha1.ComputeHash(bytes)).Replace("-", string.Empty);
    }
}

public static class AbpBundlingApplicationBuilderExtensions
{
    public static IAppBuilder UseAbpBundling(this IAppBuilder app)
    {
        Check.NotNull(app, nameof(app));

        var syncRoot = new object();
        AbpBundleMiddleware? middleware = TryCreateMiddleware(app);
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

    private static AbpBundleMiddleware? TryCreateMiddleware(IAppBuilder app)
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

        var services = bootstrapper.ServiceProvider;
        var store = services.GetRequiredService<IBundleStore>();
        var options = services.GetRequiredService<IOptions<AbpBundlingOptions>>();
        return new AbpBundleMiddleware(store, options);
    }
}
