using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;

namespace Abp.AspNet.SampleApp;

[DependsOn(
    typeof(AbpEntityFrameworkModule),
    typeof(AbpAspNetIdentityEntityFrameworkModule),
    typeof(AbpAspNetAuditLoggingModule),
    typeof(AbpAspNetSettingManagementModule),
    typeof(SampleAppDomainModule)
)]
public class SampleAppEntityFrameworkModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Effort.EF6 is intentionally not used by the sample runtime.
        // The sample uses SQL Server via ConnectionStrings:Default and runs migrations
        // through the Abp.AspNet.SampleApp.DbMigrator console project.
        // context.Services.AddSingleton<DbConnection>(_ =>
        //     Effort.DbConnectionFactory.CreateTransient()
        // );

        context.Services.AddAbpDbContext<SampleDbContext>(options =>
        {
            options.UseSqlServer();
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IBookRepository, BookRepository>();
        context.Services.AddTransient<IAuthorRepository, AuthorRepository>();
        context.Services.AddTransient<IIdentityUserRepository, EfIdentityUserRepository<SampleDbContext>>();
        context.Services.AddTransient<IIdentityRoleRepository, EfIdentityRoleRepository<SampleDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<SampleDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<SampleDbContext>>();
        context.Services.AddTransient<SampleAppDataSeedContributor>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<SampleDbContext>>();
    }
}
