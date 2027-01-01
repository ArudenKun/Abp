using System;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.VirtualFileSystem;

/// <summary>
/// Serves embedded or physical UI assets when IIS maps a static path directly to a
/// System.Web handler (bypassing the managed OWIN middleware pipeline for static extensions).
/// </summary>
public class AbpVirtualFilesHttpHandler : IHttpHandler
{
    public bool IsReusable => false;

    public virtual void ProcessRequest(HttpContext context)
    {
        var bootstrapper = AbpOwinBootstrapper.Current;
        if (bootstrapper == null || !bootstrapper.IsInitialized)
        {
            context.Response.StatusCode = 404;
            return;
        }

        if (!AbpVirtualFilesMiddleware.IsSupportedMethod(context.Request.HttpMethod))
        {
            context.Response.StatusCode = 404;
            return;
        }

        var services = bootstrapper.ServiceProvider;
        var options = services.GetRequiredService<IOptions<AbpMvcVirtualFileSystemOptions>>().Value;
        if (!options.EnableVirtualStaticFiles)
        {
            context.Response.StatusCode = 404;
            return;
        }

        var path = context.Request.Path;
        var applicationPath = context.Request.ApplicationPath;
        if (!string.IsNullOrEmpty(applicationPath) &&
            !string.Equals(applicationPath, "/", StringComparison.Ordinal) &&
            path.StartsWith(applicationPath, StringComparison.OrdinalIgnoreCase))
        {
            path = path.Substring(applicationPath!.Length);
        }

        var resolver = services.GetRequiredService<AbpVirtualFileAssetResolver>();
        if (!resolver.TryGetAsset(path, includePhysicalFiles: true, out var asset) ||
            asset == null)
        {
            context.Response.StatusCode = 404;
            return;
        }

        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        context.Response.Headers["ETag"] = asset.ETag;
        context.Response.Headers["Cache-Control"] =
            "public,max-age=" + (long)options.StaticFileCacheMaxAge.TotalSeconds;
        context.Response.Headers["Last-Modified"] =
            asset.LastModified.ToUniversalTime().ToString("R");

        if (AbpVirtualFilesMiddleware.IsNotModified(
                context.Request.Headers["If-None-Match"],
                asset.ETag))
        {
            context.Response.StatusCode = 304;
            return;
        }

        context.Response.StatusCode = 200;
        context.Response.ContentType = asset.ContentType;
        context.Response.AppendHeader("Content-Length", asset.Content.Length.ToString());

        if (!string.Equals(
                context.Request.HttpMethod,
                "HEAD",
                StringComparison.OrdinalIgnoreCase))
        {
            context.Response.BinaryWrite(asset.Content);
        }
    }
}
