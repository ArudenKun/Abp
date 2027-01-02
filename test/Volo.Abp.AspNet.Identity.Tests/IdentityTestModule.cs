using System.Data.Common;
using System.Data.Entity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.EntityFramework.DependencyInjection;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFramework;
using Volo.Abp.Identity.Owin;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.TenantManagement;

namespace Volo.Abp.AspNet.Identity.Tests;

public class TestIdentityDbContext : AbpIdentityDbContext<TestIdentityDbContext>
{
    public TestIdentityDbContext(DbConnection connection)
        : base(connection, contextOwnsConnection: false)
    {
    }

    protected override void OnModelCreating(DbModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureFeatureManagement();
    }
}

public class TestPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public const string TestPermission = "Test.Permission";
    public const string TestManagementPermission = "Test.ManageResource";
    public const string TestResourceName = "Test.Book";
    public const string TestResourcePermission = "Test.Book.Read";
    public const string TestResourceDeletePermission = "Test.Book.Delete";

    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup("Test", new FixedLocalizableString("Test"));
        group.AddPermission(TestPermission, new FixedLocalizableString("Test permission"));
        group.AddPermission(
            TestManagementPermission,
            new FixedLocalizableString("Manage resource permissions")
        );

        context.AddResourcePermission(
            TestResourcePermission,
            TestResourceName,
            TestManagementPermission,
            new FixedLocalizableString("Read book")
        );
        context.AddResourcePermission(
            TestResourceDeletePermission,
            TestResourceName,
            TestManagementPermission,
            new FixedLocalizableString("Delete book")
        );
    }
}

[DependsOn(
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpAspNetIdentityApplicationModule),
    typeof(AbpAspNetIdentityOwinModule),
    typeof(AbpAspNetIdentityEntityFrameworkModule),
    typeof(AbpAspNetPermissionManagementApplicationModule),
    typeof(AbpTenantManagementApplicationModule)
)]
public class IdentityTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<PermissionManagementOptions>(options =>
        {
            options.SaveStaticPermissionsToDatabase = false;
            options.IsDynamicPermissionStoreEnabled = false;
        });

        Configure<FeatureManagementOptions>(options =>
        {
            options.SaveStaticFeaturesToDatabase = false;
            options.IsDynamicFeatureStoreEnabled = false;
        });

        context.Services.AddSingleton<DbConnection>(_ =>
            Effort.DbConnectionFactory.CreateTransient()
        );

        context.Services.AddAbpDbContext<TestIdentityDbContext>(options =>
        {
            options.AddDefaultRepositories(includeAllEntities: true);
        });

        context.Services.AddTransient<IIdentityUserRepository, EfIdentityUserRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityRoleRepository, EfIdentityRoleRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityClaimTypeRepository, EfIdentityClaimTypeRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IOrganizationUnitRepository, EfOrganizationUnitRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentitySecurityLogRepository, EfIdentitySecurityLogRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentitySessionRepository, EfIdentitySessionRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityLinkUserRepository, EfIdentityLinkUserRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityUserDelegationRepository, EfIdentityUserDelegationRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityUserPasskeyRepository, EfIdentityUserPasskeyRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityUserPasswordHistoryRepository, EfIdentityUserPasswordHistoryRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IIdentityUserTokenRepository, EfIdentityUserTokenRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IPermissionGrantRepository, EfPermissionGrantRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IResourcePermissionGrantRepository, EfResourcePermissionGrantRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IPermissionDefinitionRecordRepository, EfPermissionDefinitionRecordRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IPermissionGroupDefinitionRecordRepository, EfPermissionGroupDefinitionRecordRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<ITenantRepository, EfTenantRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IFeatureDefinitionRecordRepository, EfFeatureDefinitionRecordRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IFeatureGroupDefinitionRecordRepository, EfFeatureGroupDefinitionRecordRepository<TestIdentityDbContext>>();
        context.Services.AddTransient<IFeatureValueRepository, EfFeatureValueRepository<TestIdentityDbContext>>();
    }
}
