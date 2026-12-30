using System;
using System.Web.Mvc;
using System.Web.Routing;
using Volo.Abp;
using Volo.Abp.AspNet.Owin;

namespace Abp.AspNet.SampleApp;

public class SampleAppWebApplication : AbpWebApplication<SampleAppWebModule>
{
    protected override void Application_Start(object sender, EventArgs e)
    {
        AreaRegistration.RegisterAllAreas();
        RouteTable.Routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
        RouteTable.Routes.MapRoute(
            name: "Default",
            url: "{controller}/{action}/{id}",
            defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
        );

        base.Application_Start(sender, e);
    }
}
