using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.AspNet;
using Volo.Abp.Caching;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;
using Volo.Abp.ObjectExtending;
using Volo.Abp.ObjectExtending.Modularity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Threading;

namespace Volo.Abp.Identity;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpDddDomainModule),
    typeof(AbpObjectExtendingModule),
    typeof(AbpCachingModule)
)]
public class AbpAspNetIdentityModule : AbpModule
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            options.IsRemoteRefreshEnabled = false;
        });
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        services.TryAddTransient<IdentityUserStore>();
        services.TryAddTransient<IdentityRoleStore>();
        services.TryAddTransient<IdentityUserManager>();
        services.TryAddTransient<IdentityRoleManager>();
        services.TryAddTransient<IdentityAccountManager>();
        services.TryAddTransient<IUserRoleFinder, UserRoleFinder>();
        services.TryAddTransient<IdentityDynamicClaimsPrincipalContributor>();
        services.TryAddTransient<IdentityDynamicClaimsPrincipalContributorCache>();

        services.Configure<AbpIdentityOptions>(_ => { });
        services.Configure<IdentityDynamicClaimsPrincipalContributorCacheOptions>(_ => { });
        services.Configure<AbpClaimsPrincipalFactoryOptions>(options =>
        {
            if (!options.DynamicContributors.Contains(typeof(IdentityDynamicClaimsPrincipalContributor)))
            {
                options.DynamicContributors.Add(typeof(IdentityDynamicClaimsPrincipalContributor));
            }
        });
    }

    public override void PostConfigureServices(ServiceConfigurationContext context)
    {
        OneTimeRunner.Run(() =>
        {
            ModuleExtensionConfigurationHelper.ApplyEntityConfigurationToEntity(
                IdentityModuleExtensionConsts.ModuleName,
                IdentityModuleExtensionConsts.EntityNames.User,
                typeof(IdentityUser)
            );

            ModuleExtensionConfigurationHelper.ApplyEntityConfigurationToEntity(
                IdentityModuleExtensionConsts.ModuleName,
                IdentityModuleExtensionConsts.EntityNames.Role,
                typeof(IdentityRole)
            );
        });
    }
}
