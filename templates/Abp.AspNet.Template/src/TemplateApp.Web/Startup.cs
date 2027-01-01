using System;
using System.IO;
using System.Web.Http;
using Microsoft.Owin;
using Owin;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc.UI.Bundling;
using Volo.Abp.AspNet.Mvc.VirtualFileSystem;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.AspNet.WebApi;
using Volo.Abp.AspNet.WebApi.Swagger;
using Volo.Abp.Identity.Owin;

[assembly: OwinStartup(typeof(TemplateApp.Startup))]

namespace TemplateApp;

public class Startup
{
    public void Configuration(IAppBuilder app)
    {
        app.UseAbpVirtualFiles();
        app.UseAbpBundling();

        app.MapWhen(
            context => !IsStaticFileRequest(context.Request),
            abpApp =>
            {
                abpApp.UseAbpIdentityOwin();
                abpApp.UseAbp();

                var httpConfig = new HttpConfiguration();
                httpConfig.MapHttpAttributeRoutes();

                abpApp.UseAbpSwagger(
                    httpConfig,
                    options =>
                    {
                        options.IsEnabled = AbpAspNetHostEnvironment.IsDevelopment();
                        options.Title = "TemplateApp API";
                    }
                );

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

        if (path.StartsWith("/Content/", StringComparison.OrdinalIgnoreCase))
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
               extension.Equals(".svg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".ico", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".gif", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".woff", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".woff2", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".ttf", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".eot", StringComparison.OrdinalIgnoreCase) ||
               extension.Equals(".map", StringComparison.OrdinalIgnoreCase);
    }
}