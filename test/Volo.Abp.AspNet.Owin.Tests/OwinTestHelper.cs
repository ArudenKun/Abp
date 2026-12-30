using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Principal;
using System.Threading.Tasks;
using Microsoft.Owin;
using Owin;

namespace Volo.Abp.AspNet.Owin.Tests;

internal static class OwinTestHelper
{
    public static OwinContext CreateContext(
        string method = "GET",
        string scheme = "http",
        string host = "localhost",
        string pathBase = "",
        string path = "/",
        string queryString = "",
        string remoteIpAddress = "203.0.113.10",
        int responseStatusCode = 200,
        string? userAgent = null,
        string? acceptLanguage = null,
        bool includeRemoteIpAddress = true,
        IPrincipal? user = null,
        IList<Action>? onSendingHeaders = null)
    {
        var requestHeaders = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Host"] = new[] { host }
        };

        if (userAgent != null)
        {
            requestHeaders["User-Agent"] = new[] { userAgent };
        }

        if (acceptLanguage != null)
        {
            requestHeaders["Accept-Language"] = new[] { acceptLanguage };
        }

        var environment = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
        {
            ["owin.RequestScheme"] = scheme,
            ["owin.RequestMethod"] = method,
            ["owin.RequestPathBase"] = pathBase,
            ["owin.RequestPath"] = path,
            ["owin.RequestQueryString"] = queryString,
            ["owin.RequestProtocol"] = "HTTP/1.1",
            ["owin.RequestHeaders"] = requestHeaders,
            ["owin.RequestBody"] = Stream.Null,
            ["owin.ResponseStatusCode"] = responseStatusCode,
            ["owin.ResponseHeaders"] = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase),
            ["owin.ResponseBody"] = Stream.Null,
            ["server.RemotePort"] = "12345",
            ["server.LocalIpAddress"] = "127.0.0.1",
            ["server.LocalPort"] = "8080",
            ["server.IsLocal"] = true
        };

        if (includeRemoteIpAddress)
        {
            environment["server.RemoteIpAddress"] = remoteIpAddress;
        }

        if (onSendingHeaders != null)
        {
            environment["server.OnSendingHeaders"] = new Action<Action<object>, object>((callback, state) =>
            {
                onSendingHeaders.Add(() => callback(state));
            });
        }

        var context = new OwinContext(environment);

        if (user != null)
        {
            context.Request.User = user;
        }

        return context;
    }

    public static Func<IDictionary<string, object>, Task> BuildPipeline(IAppBuilder app)
    {
        return (Func<IDictionary<string, object>, Task>)app.Build(
            typeof(Func<IDictionary<string, object>, Task>)
        );
    }
}
