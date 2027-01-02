using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.EntityFramework;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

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
        context.Services.AddTransient<IIdentityClaimTypeRepository, EfIdentityClaimTypeRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IOrganizationUnitRepository, EfOrganizationUnitRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentitySecurityLogRepository, EfIdentitySecurityLogRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentitySessionRepository, EfIdentitySessionRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityLinkUserRepository, EfIdentityLinkUserRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityUserDelegationRepository, EfIdentityUserDelegationRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityUserPasskeyRepository, EfIdentityUserPasskeyRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityUserPasswordHistoryRepository, EfIdentityUserPasswordHistoryRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IIdentityUserTokenRepository, EfIdentityUserTokenRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IPermissionDefinitionRecordRepository, EfPermissionDefinitionRecordRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IPermissionGroupDefinitionRecordRepository, EfPermissionGroupDefinitionRecordRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<ISettingDefinitionRecordRepository, EfSettingDefinitionRecordRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IFeatureDefinitionRecordRepository, EfFeatureDefinitionRecordRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IFeatureGroupDefinitionRecordRepository, EfFeatureGroupDefinitionRecordRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IFeatureValueRepository, EfFeatureValueRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IDatabaseBlobContainerRepository, EfDatabaseBlobContainerRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<IDatabaseBlobRepository, EfDatabaseBlobRepository<TemplatePrefixDbContext>>();
        context.Services.AddTransient<ITenantRepository, EfTenantRepository<TemplatePrefixDbContext>>();
        context.Services.Replace(ServiceDescriptor.Transient<IBackgroundJobStore, EfBackgroundJobStore<TemplatePrefixDbContext>>());
    }
}
