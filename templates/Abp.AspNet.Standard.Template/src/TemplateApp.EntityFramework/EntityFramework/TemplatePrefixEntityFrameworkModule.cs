using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;

namespace TemplateApp.EntityFramework;

[DependsOn(
    typeof(AbpEntityFrameworkModule),
    typeof(AbpAspNetIdentityEntityFrameworkModule),
    typeof(TemplatePrefixDomainModule)
)]
public class TemplatePrefixEntityFrameworkModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        TemplatePrefixEfCoreEntityExtensionMappings.Configure();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<TemplatePrefixDbContext>(options =>
        {
            options.UseSqlServer();
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IIdentityUserRepository, EfIdentityUserRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityRoleRepository, EfIdentityRoleRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<TemplatePrefixDbContext>>();
    }
}
