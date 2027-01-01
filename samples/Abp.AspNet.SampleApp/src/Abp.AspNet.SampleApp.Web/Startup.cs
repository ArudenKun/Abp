using System;
using System.IO;
using System.Web.Http;
using Hangfire.Dashboard;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Volo.Abp.AspNet.Mvc.VirtualFileSystem;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.SignalR;
using Volo.Abp.AspNet.WebApi;
using Volo.Abp.AspNet.WebApi.Swagger;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.AspNet.BackgroundJobs.Hangfire;
using Volo.Abp.AspNet.Hangfire;
using Volo.Abp.Identity.Owin;

[assembly: OwinStartup(typeof(Abp.AspNet.SampleApp.Startup))]

namespace Abp.AspNet.SampleApp;

public class Startup
{
    public void Configuration(IAppBuilder app)
    {
        app.UseAbpVirtualFiles();
        app.UseAbpBundling();

        // Keep static files completely outside the ABP OWIN pipeline. IIS/System.Web
        // serves root web-root (wwwroot) assets through the static file handler; this
        // branch is a safety net for hosts that route static requests through OWIN anyway.
        app.MapWhen(
            context => !IsStaticFileRequest(context.Request),
            abpApp =>
            {
                abpApp.UseAbpIdentityOwin();

                abpApp.UseAbp();
                abpApp.UseAbpDynamicClaims();
                abpApp.UseAbpSerilogEnrichers();

                abpApp.UseAbpHangfireDashboard(
                    "/hangfire",
                    options =>
                    {
                        options.AsyncAuthorization = new IDashboardAsyncAuthorizationFilter[]
                        {
                            new AbpHangfireAuthorizationFilter(
                                enableTenant: false,
                                requiredPermissionName: null,
                                requiredRoleNames: new[] { "admin" }
                            )
                        };
                    }
                );

                abpApp.UseAbpSignalR();

                var httpConfig = new HttpConfiguration();
                httpConfig.MapHttpAttributeRoutes();

                abpApp.UseAbpSwagger(
                    httpConfig,
                    options =>
                    {
                        options.IsEnabled = AbpAspNetHostEnvironment.IsDevelopment();
                        options.Title = "SampleApp API";
                    }
                );

                // UseAbpWebApi registers ABP's conventional API routes (api/app/...) first.
                abpApp.UseAbpWebApi(httpConfig);

                httpConfig.Routes.MapHttpRoute(
                    name: "DefaultApi",
                    routeTemplate: "api/{controller}/{action}/{id}",
                    defaults: new { id = RouteParameter.Optional }
                );
            }
        );
    }

    private static bool IsStaticFileRequest(IOwinRequest request)
    {
        var path = request.Path.Value ?? string.Empty;

        if (path.StartsWith("/hangfire", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (path.StartsWith("/.well-known", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/devtools", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var extension = Path.GetExtension(path);
        if (string.IsNullOrEmpty(extension))
        {
            return false;
        }

        return extension.Equals(".css", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".js", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".mjs", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".map", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".json", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".svg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".ico", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".gif", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".webp", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".woff", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".woff2", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".ttf", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".eot", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".otf", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".xml", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".html", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".htm", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".wasm", StringComparison.OrdinalIgnoreCase);
    }
}
