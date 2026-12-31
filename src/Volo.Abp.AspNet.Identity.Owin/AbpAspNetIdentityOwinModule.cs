using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Modularity;

namespace Volo.Abp.Identity.Owin;

[DependsOn(
    typeof(AbpAspNetIdentityModule),
    typeof(AbpAspNetOwinModule)
)]
public class AbpAspNetIdentityOwinModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient<IdentityLogInManager>();
        context.Services.TryAddTransient<IdentitySignInManager>(serviceProvider =>
        {
            var owinContext = serviceProvider
                .GetRequiredService<IOwinContextAccessor>()
                .Context;

            if (owinContext == null)
            {
                throw new AbpException(
                    "There is no active OWIN context. IdentitySignInManager can only be resolved during an OWIN request."
                );
            }

            return new IdentitySignInManager(
                serviceProvider.GetRequiredService<IdentityUserManager>(),
                owinContext.Authentication
            );
        });
    }
}
