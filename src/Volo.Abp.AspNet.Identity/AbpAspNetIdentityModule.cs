using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Volo.Abp.Identity;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpDddDomainModule)
)]
public class AbpAspNetIdentityModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddTransient<IdentityUserStore>();
        services.TryAddTransient<IdentityRoleStore>();
        services.TryAddTransient<IdentityUserManager>();
        services.TryAddTransient<IdentityRoleManager>();

        services.Configure<AbpIdentityOptions>(_ => { });
    }
}
