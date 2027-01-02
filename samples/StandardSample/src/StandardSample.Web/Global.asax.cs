using System;
using System.IO;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Volo.Abp.AspNet.Hosting;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Owin;

namespace StandardSample;

public class StandardSampleWebApplication : AbpWebApplication<StandardSampleWebModule>
{
    protected override void Application_Start(object sender, EventArgs e)
    {
        AreaRegistration.RegisterAllAreas();
        RouteTable.Routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
        RouteTable.Routes.IgnoreAbpStaticFiles();
        RouteTable.Routes.MapRoute(
            name: "Default",
            url: "{controller}/{action}/{id}",
            defaults: new
            {
                controller = "Home",
                action = "Index",
                id = UrlParameter.Optional,
            }
        );

        ConfigureBootstrapper(options =>
        {
            var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            var logBasePath = HostingEnvironment.MapPath("~/") ?? baseDirectory;
            logBasePath = logBasePath.TrimEnd('\\', '/');
            var environmentName = AbpAspNetHostEnvironment.GetEnvironmentName();

            Directory.CreateDirectory(Path.Combine(logBasePath, "App_Data", "Logs"));
            Environment.SetEnvironmentVariable("LOG_BASE_PATH", logBasePath);

            options.ApplicationName = "StandardSample";
            options.Environment = environmentName;
            options.Configuration.BasePath = baseDirectory;
            options.Configuration.EnvironmentName = environmentName;
            options.Configuration.Optional = false;

            options.Services.AddSerilog(
                (serviceProvider, loggerConfiguration) =>
                {
                    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                    loggerConfiguration
                        .ReadFrom.Configuration(configuration)
                        .ReadFrom.Services(serviceProvider);
                }
            );
        });

        base.Application_Start(sender, e);
    }
}
