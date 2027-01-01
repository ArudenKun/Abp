using TemplateApp.Authors;
using TemplateApp.Books;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AuditLogging;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;

namespace TemplateApp;

[DependsOn(
    typeof(AbpEntityFrameworkModule),
    typeof(AbpAspNetIdentityEntityFrameworkModule),
    typeof(AbpAspNetAuditLoggingModule),
    typeof(AbpAspNetSettingManagementModule),
    typeof(TemplatePrefixDomainModule)
)]
public class TemplatePrefixEntityFrameworkModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Effort.EF6 is intentionally not used by the sample runtime.
        // The sample uses SQL Server via ConnectionStrings:Default and runs migrations
        // through the TemplateApp.DbMigrator console project.
        // context.Services.AddSingleton<DbConnection>(_ =>
        //     Effort.DbConnectionFactory.CreateTransient()
        // );

        context.Services.AddAbpDbContext<TemplatePrefixDbContext>(options =>
        {
            options.UseSqlServer();
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IBookRepository, BookRepository>();
        context.Services.AddTransient<IAuthorRepository, AuthorRepository>();
        context.Services.AddTransient<IIdentityUserRepository, EfIdentityUserRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityRoleRepository, EfIdentityRoleRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<TemplatePrefixDataSeedContributor>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<TemplatePrefixDbContext>>();
    }
}
