using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;

namespace StandardSample.EntityFramework;

[DependsOn(
    typeof(AbpEntityFrameworkModule),
    typeof(AbpAspNetIdentityEntityFrameworkModule),
    typeof(StandardSampleDomainModule)
)]
public class StandardSampleEntityFrameworkModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        StandardSampleEfCoreEntityExtensionMappings.Configure();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<StandardSampleDbContext>(options =>
        {
            options.UseSqlServer();
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IIdentityUserRepository, EfIdentityUserRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityRoleRepository, EfIdentityRoleRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<StandardSampleDbContext>>();
    }
}
