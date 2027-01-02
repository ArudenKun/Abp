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
        context.Services.AddTransient<IIdentityClaimTypeRepository, EfIdentityClaimTypeRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IOrganizationUnitRepository, EfOrganizationUnitRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentitySecurityLogRepository, EfIdentitySecurityLogRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentitySessionRepository, EfIdentitySessionRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityLinkUserRepository, EfIdentityLinkUserRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityUserDelegationRepository, EfIdentityUserDelegationRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityUserPasskeyRepository, EfIdentityUserPasskeyRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityUserPasswordHistoryRepository, EfIdentityUserPasswordHistoryRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IIdentityUserTokenRepository, EfIdentityUserTokenRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IPermissionDefinitionRecordRepository, EfPermissionDefinitionRecordRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IPermissionGroupDefinitionRecordRepository, EfPermissionGroupDefinitionRecordRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<ISettingRepository, EfSettingRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<ISettingDefinitionRecordRepository, EfSettingDefinitionRecordRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IFeatureDefinitionRecordRepository, EfFeatureDefinitionRecordRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IFeatureGroupDefinitionRecordRepository, EfFeatureGroupDefinitionRecordRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IFeatureValueRepository, EfFeatureValueRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IDatabaseBlobContainerRepository, EfDatabaseBlobContainerRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<IDatabaseBlobRepository, EfDatabaseBlobRepository<StandardSampleDbContext>>();
        context.Services.AddTransient<ITenantRepository, EfTenantRepository<StandardSampleDbContext>>();
        context.Services.Replace(ServiceDescriptor.Transient<IBackgroundJobStore, EfBackgroundJobStore<StandardSampleDbContext>>());
    }
}
