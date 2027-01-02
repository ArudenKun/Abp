using System;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Bundling;
using Volo.Abp.AspNet.Owin;

namespace Volo.Abp.AspNet.Mvc.UI.Bundling;

/// <summary>
/// Serves generated bundles when IIS routes bundle requests directly to a System.Web handler
/// (which bypasses the managed OWIN middleware pipeline for static extensions).
/// </summary>
public class AbpBundleHttpHandler : IHttpHandler
{
    public bool IsReusable => false;

    public void ProcessRequest(HttpContext context)
    {
        var bootstrapper = AbpOwinBootstrapper.Current;
        if (bootstrapper == null || !bootstrapper.IsInitialized)
        {
            context.Response.StatusCode = 404;
            return;
        }

        var store = bootstrapper.ServiceProvider.GetRequiredService<IBundleStore>();
        var path = context.Request.Path;
        var applicationPath = context.Request.ApplicationPath;
        if (!string.IsNullOrEmpty(applicationPath) &&
            !string.Equals(applicationPath, "/", StringComparison.Ordinal) &&
            path.StartsWith(applicationPath, StringComparison.OrdinalIgnoreCase))
        {
            path = path.Substring(applicationPath!.Length);
        }

        path = "/" + path.TrimStart('/');
        if (!store.TryGet(path, out var content) || content == null)
        {
            context.Response.StatusCode = 404;
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(content);
        var etag = "\"" + ComputeHash(bytes) + "\"";

        context.Response.Cache.SetCacheability(HttpCacheability.Public);
        context.Response.Cache.SetMaxAge(TimeSpan.FromDays(365));
        context.Response.Cache.SetETag(etag);

        var ifNoneMatch = context.Request.Headers["If-None-Match"];
        if (string.Equals(ifNoneMatch, etag, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 304;
            return;
        }

        context.Response.StatusCode = 200;
        context.Response.ContentType = path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)
            ? "text/css; charset=utf-8"
            : "application/javascript; charset=utf-8";
        context.Response.ContentEncoding = Encoding.UTF8;
        context.Response.AppendHeader("Content-Length", bytes.Length.ToString());

        if (!string.Equals(context.Request.HttpMethod, "HEAD", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.OutputStream.Write(bytes, 0, bytes.Length);
        }
    }

    private static string ComputeHash(byte[] bytes)
    {
        using var sha1 = SHA1.Create();
        return BitConverter.ToString(sha1.ComputeHash(bytes)).Replace("-", string.Empty);
    }
}
