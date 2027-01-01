using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Owin;
using Owin;
using Swashbuckle.Application;

namespace Volo.Abp.AspNet.WebApi.Swagger;

public static class AbpSwaggerExtensions
{
    public static IAppBuilder UseAbpSwagger(
        this IAppBuilder app,
        HttpConfiguration config,
        Action<AbpSwaggerOptions>? configure = null
    )
    {
        Check.NotNull(app, nameof(app));
        Check.NotNull(config, nameof(config));

        var options = new AbpSwaggerOptions();
        configure?.Invoke(options);
        if (!options.IsEnabled)
        {
            return app;
        }

        config
            .EnableSwagger(c =>
            {
                c.SingleApiVersion(options.Version, options.Title);
                c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                if (!string.IsNullOrWhiteSpace(options.XmlCommentsPath) &&
                    File.Exists(options.XmlCommentsPath))
                {
                    c.IncludeXmlComments(options.XmlCommentsPath!);
                }
            })
            .EnableSwaggerUi(c =>
            {
                if (options.EnableAntiForgerySupport)
                {
                    c.InjectJavaScript(
                        typeof(AbpSwaggerExtensions).Assembly,
                        "Volo.Abp.AspNet.WebApi.Swagger.SwaggerAntiForgery.js",
                        false
                    );
                }
            });

        var redirectPath = "/" + (options.UiRedirectPath ?? "/swagger").Trim('/');
        var indexPath = "/" + (options.UiIndexPath ?? "/swagger/ui/index").Trim('/');

        app.Use(async (context, next) =>
        {
            var path = context.Request.Path.Value ?? string.Empty;
            if (string.Equals(path.TrimEnd('/'), redirectPath, StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 302;
                context.Response.Headers.Set("Location", context.Request.PathBase + indexPath);
                return;
            }

            await next();
        });

        return app;
    }
}
