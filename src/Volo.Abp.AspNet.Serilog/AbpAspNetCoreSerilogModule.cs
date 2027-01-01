using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNetCore.Serilog;

[DependsOn(typeof(AbpAspNetOwinModule))]
public class AbpAspNetCoreSerilogModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient<AbpSerilogMiddleware>();
    }
}
