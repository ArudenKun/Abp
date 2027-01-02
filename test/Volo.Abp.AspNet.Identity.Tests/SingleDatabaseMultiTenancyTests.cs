using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SecurityLog;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class SingleDatabaseMultiTenancyTests
{
    private const string Password = "1q2w3E*";

    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<IdentityTestModule>();
        app.Initialize();
        return app;
    }

    private static async Task WithUnitOfWorkAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task> action
    )
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    [Fact]
    public async Task Single_Database_Should_Isolate_IMultiTenant_Entities_And_Support_Disabling_Filter()
    {
        using var app = CreateApp();
        var tenant1Id = Guid.Empty;
        var tenant2Id = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var tenantManager = services.GetRequiredService<ITenantManager>();
            var tenantRepository = services.GetRequiredService<ITenantRepository>();

            var tenant1 = await tenantManager.CreateAsync("TenantOne");
            await tenantRepository.InsertAsync(tenant1, autoSave: true);
            tenant1Id = tenant1.Id;

            var tenant2 = await tenantManager.CreateAsync("TenantTwo");
            await tenantRepository.InsertAsync(tenant2, autoSave: true);
            tenant2Id = tenant2.Id;
        });

        var dataSeeder = app.ServiceProvider.GetRequiredService<IIdentityDataSeeder>();
        await dataSeeder.SeedAsync("host@example.com", Password, null, "admin");
        await dataSeeder.SeedAsync("tenant1@example.com", Password, tenant1Id, "admin");
        await dataSeeder.SeedAsync("tenant2@example.com", Password, tenant2Id, "admin");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var dataFilter = services.GetRequiredService<IDataFilter>();
            var userRepository = services.GetRequiredService<IRepository<IdentityUser, Guid>>();
            var roleRepository = services.GetRequiredService<IRepository<IdentityRole, Guid>>();

            var hostUsers = await userRepository.GetListAsync();
            var hostUser = Assert.Single(hostUsers);
            Assert.Null(hostUser.TenantId);
            Assert.Equal("host@example.com", hostUser.Email);

            var hostRoles = await roleRepository.GetListAsync();
            var hostRole = Assert.Single(hostRoles);
            Assert.Null(hostRole.TenantId);

            using (currentTenant.Change(tenant1Id))
            {
                var users = await userRepository.GetListAsync();
                var user = Assert.Single(users);
                Assert.Equal(tenant1Id, user.TenantId);
                Assert.Equal("tenant1@example.com", user.Email);

                var roles = await roleRepository.GetListAsync();
                var role = Assert.Single(roles);
                Assert.Equal(tenant1Id, role.TenantId);
            }

            using (currentTenant.Change(tenant2Id))
            {
                var users = await userRepository.GetListAsync();
                var user = Assert.Single(users);
                Assert.Equal(tenant2Id, user.TenantId);
                Assert.Equal("tenant2@example.com", user.Email);

                var roles = await roleRepository.GetListAsync();
                var role = Assert.Single(roles);
                Assert.Equal(tenant2Id, role.TenantId);
            }

            using (dataFilter.Disable<IMultiTenant>())
            {
                var allUsers = await userRepository.GetListAsync();
                Assert.Equal(3, allUsers.Count);
                Assert.Contains(allUsers, x => x.TenantId == null);
                Assert.Contains(allUsers, x => x.TenantId == tenant1Id);
                Assert.Contains(allUsers, x => x.TenantId == tenant2Id);

                var allRoles = await roleRepository.GetListAsync();
                Assert.Equal(3, allRoles.Count);
            }
        });
    }

    [Fact]
    public async Task Single_Database_Should_Isolate_Permission_Grants_And_Feature_Provider_Values()
    {
        using var app = CreateApp();
        var tenant1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenant2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
            var currentTenant = services.GetRequiredService<ICurrentTenant>();

            await grantRepository.InsertAsync(
                new PermissionGrant(
                    Guid.NewGuid(),
                    "SingleDb.HostPermission",
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                ),
                autoSave: true
            );

            using (currentTenant.Change(tenant1Id))
            {
                await grantRepository.InsertAsync(
                    new PermissionGrant(
                        Guid.NewGuid(),
                        "SingleDb.TenantOnePermission",
                        RolePermissionValueProvider.ProviderName,
                        "admin",
                        tenant1Id
                    ),
                    autoSave: true
                );
            }

            using (currentTenant.Change(tenant2Id))
            {
                await grantRepository.InsertAsync(
                    new PermissionGrant(
                        Guid.NewGuid(),
                        "SingleDb.TenantTwoPermission",
                        RolePermissionValueProvider.ProviderName,
                        "admin",
                        tenant2Id
                    ),
                    autoSave: true
                );
            }

            var featureManager = services.GetRequiredService<IFeatureManager>();
            await featureManager.SetAsync(
                TestFeatureDefinitionProvider.ToggleFeature,
                "true",
                TenantFeatureValueProvider.ProviderName,
                tenant1Id.ToString()
            );
            await featureManager.SetAsync(
                TestFeatureDefinitionProvider.ToggleFeature,
                "false",
                TenantFeatureValueProvider.ProviderName,
                tenant2Id.ToString()
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var dataFilter = services.GetRequiredService<IDataFilter>();

            var hostGrants = await grantRepository.GetListAsync(
                RolePermissionValueProvider.ProviderName,
                "admin"
            );
            Assert.Contains(hostGrants, x => x.Name == "SingleDb.HostPermission");
            Assert.DoesNotContain(hostGrants, x => x.Name == "SingleDb.TenantOnePermission");
            Assert.DoesNotContain(hostGrants, x => x.Name == "SingleDb.TenantTwoPermission");

            using (currentTenant.Change(tenant1Id))
            {
                var grants = await grantRepository.GetListAsync(
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                );
                Assert.Contains(grants, x => x.Name == "SingleDb.TenantOnePermission");
                Assert.DoesNotContain(grants, x => x.Name == "SingleDb.HostPermission");
                Assert.DoesNotContain(grants, x => x.Name == "SingleDb.TenantTwoPermission");
            }

            using (currentTenant.Change(tenant2Id))
            {
                var grants = await grantRepository.GetListAsync(
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                );
                Assert.Contains(grants, x => x.Name == "SingleDb.TenantTwoPermission");
                Assert.DoesNotContain(grants, x => x.Name == "SingleDb.HostPermission");
            }

            using (dataFilter.Disable<IMultiTenant>())
            {
                var allGrants = await grantRepository.GetListAsync(
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                );
                Assert.Equal(3, allGrants.Count);
            }

            var featureManager = services.GetRequiredService<IFeatureManager>();
            var tenant1Feature = await featureManager.GetOrNullWithProviderAsync(
                TestFeatureDefinitionProvider.ToggleFeature,
                TenantFeatureValueProvider.ProviderName,
                tenant1Id.ToString()
            );
            Assert.Equal("true", tenant1Feature.Value);

            var tenant2Feature = await featureManager.GetOrNullWithProviderAsync(
                TestFeatureDefinitionProvider.ToggleFeature,
                TenantFeatureValueProvider.ProviderName,
                tenant2Id.ToString()
            );
            Assert.Equal("false", tenant2Feature.Value);

            var hostFeature = await featureManager.GetOrNullWithProviderAsync(
                TestFeatureDefinitionProvider.ToggleFeature,
                TenantFeatureValueProvider.ProviderName,
                null!
            );
            Assert.Equal("false", hostFeature.Value);
            Assert.NotEqual(
                TenantFeatureValueProvider.ProviderName,
                hostFeature.Provider.Name
            );
        });
    }

    [Fact]
    public async Task Single_Database_Should_Isolate_Identity_Security_Logs()
    {
        using var app = CreateApp();
        var tenant1Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var tenant2Id = Guid.Parse("22222222-2222-2222-2222-222222222222");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var securityLogRepository =
                services.GetRequiredService<IIdentitySecurityLogRepository>();
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var guidGenerator = services.GetRequiredService<IGuidGenerator>();

            await securityLogRepository.InsertAsync(
                new IdentitySecurityLog(
                    guidGenerator,
                    new SecurityLogInfo
                    {
                        ApplicationName = "SingleDb",
                        Identity = "host-user",
                        Action = "LoginSucceeded",
                        TenantId = null
                    }
                ),
                autoSave: true
            );

            using (currentTenant.Change(tenant1Id))
            {
                await securityLogRepository.InsertAsync(
                    new IdentitySecurityLog(
                        guidGenerator,
                        new SecurityLogInfo
                        {
                            ApplicationName = "SingleDb",
                            Identity = "tenant1-user",
                            Action = "LoginSucceeded",
                            TenantId = tenant1Id
                        }
                    ),
                    autoSave: true
                );
            }

            using (currentTenant.Change(tenant2Id))
            {
                await securityLogRepository.InsertAsync(
                    new IdentitySecurityLog(
                        guidGenerator,
                        new SecurityLogInfo
                        {
                            ApplicationName = "SingleDb",
                            Identity = "tenant2-user",
                            Action = "LoginSucceeded",
                            TenantId = tenant2Id
                        }
                    ),
                    autoSave: true
                );
            }
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var securityLogRepository =
                services.GetRequiredService<IIdentitySecurityLogRepository>();
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var dataFilter = services.GetRequiredService<IDataFilter>();

            var hostLogs = await securityLogRepository.GetListAsync();
            var hostLog = Assert.Single(hostLogs);
            Assert.Null(hostLog.TenantId);
            Assert.Equal("host-user", hostLog.Identity);

            using (currentTenant.Change(tenant1Id))
            {
                var logs = await securityLogRepository.GetListAsync();
                var log = Assert.Single(logs);
                Assert.Equal(tenant1Id, log.TenantId);
                Assert.Equal("tenant1-user", log.Identity);
            }

            using (currentTenant.Change(tenant2Id))
            {
                var logs = await securityLogRepository.GetListAsync();
                var log = Assert.Single(logs);
                Assert.Equal(tenant2Id, log.TenantId);
                Assert.Equal("tenant2-user", log.Identity);
            }

            using (dataFilter.Disable<IMultiTenant>())
            {
                var allLogs = await securityLogRepository.GetListAsync();
                Assert.Equal(3, allLogs.Count);
            }
        });
    }

    [Fact]
    public async Task Data_Seeder_Should_Be_Idempotent_Across_Repeated_Seeding()
    {
        using var app = CreateApp();
        var seeder = app.ServiceProvider.GetRequiredService<IDataSeeder>();

        await seeder.SeedAsync(new DataSeedContext(null));

        long firstCount = 0;
        await WithUnitOfWorkAsync(app, async services =>
        {
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
            var grants = await grantRepository.GetListAsync(
                RolePermissionValueProvider.ProviderName,
                "admin"
            );
            firstCount = grants.Count;
            Assert.True(firstCount > 0);
        });

        await seeder.SeedAsync(new DataSeedContext(null));

        await WithUnitOfWorkAsync(app, async services =>
        {
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
            var grants = await grantRepository.GetListAsync(
                RolePermissionValueProvider.ProviderName,
                "admin"
            );
            Assert.Equal(firstCount, grants.Count);
            Assert.Equal(firstCount, grants.Select(x => x.Name).Distinct().Count());
        });
    }

    [Fact]
    public async Task Permission_Data_Seeder_Should_Be_Idempotent_On_Repeated_Seeding()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var seeder = services.GetRequiredService<IPermissionDataSeeder>();
            await seeder.SeedAsync(
                RolePermissionValueProvider.ProviderName,
                "admin",
                new[] { "SingleDb.Permission.One" },
                null
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var seeder = services.GetRequiredService<IPermissionDataSeeder>();
            await seeder.SeedAsync(
                RolePermissionValueProvider.ProviderName,
                "admin",
                new[] { "SingleDb.Permission.One", "SingleDb.Permission.Two" },
                null
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
            var grants = await grantRepository.GetListAsync(
                RolePermissionValueProvider.ProviderName,
                "admin"
            );

            Assert.Equal(2, grants.Count);
            Assert.Single(grants, x => x.Name == "SingleDb.Permission.One");
            Assert.Single(grants, x => x.Name == "SingleDb.Permission.Two");
        });
    }
}
