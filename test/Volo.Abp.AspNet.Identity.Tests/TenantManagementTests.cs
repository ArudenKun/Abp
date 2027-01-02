using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class TenantManagementTests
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

    private static ClaimsPrincipal CreateAdminPrincipal()
    {
        return new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
                    new Claim(AbpClaimTypes.UserName, "admin"),
                    new Claim(AbpClaimTypes.Role, "admin")
                },
                "TestAuth"
            )
        );
    }

    private static async Task GrantTenantManagementPermissionsAsync(IServiceProvider services)
    {
        var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();
        foreach (var permission in TenantManagementPermissions.GetAll())
        {
            await grantRepository.InsertAsync(
                new PermissionGrant(
                    Guid.NewGuid(),
                    permission,
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                )
            );
        }
    }

    [Fact]
    public async Task Tenant_Management_Permissions_Should_Be_Defined()
    {
        using var app = CreateApp();
        var permissionDefinitionManager =
            app.ServiceProvider.GetRequiredService<IPermissionDefinitionManager>();

        var permissions = await permissionDefinitionManager.GetPermissionsAsync();
        var names = permissions.Select(x => x.Name).ToList();

        Assert.Contains("AbpTenantManagement.Tenants", names);
        Assert.Contains("AbpTenantManagement.Tenants.Create", names);
        Assert.Contains("AbpTenantManagement.Tenants.Update", names);
        Assert.Contains("AbpTenantManagement.Tenants.Delete", names);
        Assert.Contains("AbpTenantManagement.Tenants.ManageFeatures", names);
        Assert.Contains("AbpTenantManagement.Tenants.ManageConnectionStrings", names);
    }

    [Fact]
    public async Task TenantAppService_Should_Create_Update_Delete_And_Manage_ConnectionStrings()
    {
        using var app = CreateApp();
        var principalAccessor =
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        await WithUnitOfWorkAsync(app, GrantTenantManagementPermissionsAsync);

        var tenantId = Guid.Empty;
        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                var created = await tenantAppService.CreateAsync(
                    new TenantCreateDto
                    {
                        Name = "Acme",
                        AdminEmailAddress = "tenant-admin@example.com",
                        AdminPassword = Password
                    }
                );

                tenantId = created.Id;
                Assert.Equal("Acme", created.Name);

                var list = await tenantAppService.GetListAsync(new GetTenantsInput());
                Assert.Equal(1, list.TotalCount);
                Assert.Contains(list.Items, x => x.Id == tenantId && x.Name == "Acme");

                var updated = await tenantAppService.UpdateAsync(
                    tenantId,
                    new TenantUpdateDto
                    {
                        Name = "Acme Renamed",
                        ConcurrencyStamp = created.ConcurrencyStamp
                    }
                );
                Assert.Equal("Acme Renamed", updated.Name);

                await Assert.ThrowsAsync<BusinessException>(async () =>
                    await tenantAppService.CreateAsync(
                        new TenantCreateDto
                        {
                            Name = "ACME RENAMED",
                            AdminEmailAddress = "duplicate@example.com",
                            AdminPassword = Password
                        }
                    )
                );

                await tenantAppService.UpdateDefaultConnectionStringAsync(
                    tenantId,
                    "Server=.;Database=TenantA;Trusted_Connection=True"
                );
                Assert.Equal(
                    "Server=.;Database=TenantA;Trusted_Connection=True",
                    await tenantAppService.GetDefaultConnectionStringAsync(tenantId)
                );

                await tenantAppService.DeleteDefaultConnectionStringAsync(tenantId);
                Assert.Equal(
                    string.Empty,
                    await tenantAppService.GetDefaultConnectionStringAsync(tenantId)
                );
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                await tenantAppService.UpdateDefaultConnectionStringAsync(
                    tenantId,
                    "Server=.;Database=TenantB;Trusted_Connection=True"
                );
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantRepository = services.GetRequiredService<ITenantRepository>();
                var tenant = await tenantRepository.FindAsync(tenantId, includeDetails: true);
                Assert.NotNull(tenant);
                Assert.Equal("Acme Renamed", tenant!.Name);
                Assert.Equal(
                    "Server=.;Database=TenantB;Trusted_Connection=True",
                    tenant.FindDefaultConnectionString()
                );

                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                await tenantAppService.DeleteAsync(tenantId);
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantRepository = services.GetRequiredService<ITenantRepository>();
                Assert.Null(await tenantRepository.FindAsync(tenantId));
            });
        }
    }

    [Fact]
    public async Task TenantAppService_Should_Seed_Tenant_Admin_And_Use_Tenant_Context()
    {
        using var app = CreateApp();
        var principalAccessor =
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();

        await WithUnitOfWorkAsync(app, GrantTenantManagementPermissionsAsync);

        var tenantId = Guid.Empty;
        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                var created = await tenantAppService.CreateAsync(
                    new TenantCreateDto
                    {
                        Name = "SeedTenant",
                        AdminEmailAddress = "seed-admin@example.com",
                        AdminPassword = Password
                    }
                );
                tenantId = created.Id;
            });
        }

        await WithUnitOfWorkAsync(app, async services =>
        {
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            var userRepository = services.GetRequiredService<IIdentityUserRepository>();
            var roleRepository = services.GetRequiredService<IIdentityRoleRepository>();

            var hostUser = await userRepository.FindByNormalizedUserNameAsync("ADMIN");
            Assert.Null(hostUser);

            using (currentTenant.Change(tenantId))
            {
                var user = await userRepository.FindByNormalizedUserNameAsync("ADMIN");
                Assert.NotNull(user);
                Assert.Equal("seed-admin@example.com", user!.Email);
                Assert.Equal(tenantId, user.TenantId);

                var role = await roleRepository.FindByNormalizedNameAsync("ADMIN");
                Assert.NotNull(role);
                Assert.True(role!.IsStatic);
                Assert.Equal(tenantId, role.TenantId);
            }
        });
    }

    [Fact]
    public async Task TenantStore_Should_Cache_Invalidate_And_Resolve_ConnectionStrings()
    {
        using var app = CreateApp();
        var tenantId = Guid.NewGuid();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var tenantManager = services.GetRequiredService<ITenantManager>();
            var tenantRepository = services.GetRequiredService<ITenantRepository>();
            var tenant = await tenantManager.CreateAsync("StoreTenant");
            tenant.SetDefaultConnectionString("Server=.;Database=StoreTenant;Trusted_Connection=True");
            await tenantRepository.InsertAsync(tenant, autoSave: true);
            tenantId = tenant.Id;
        });

        await WithUnitOfWorkAsync(app, GrantTenantManagementPermissionsAsync);

        var tenantStore = app.ServiceProvider.GetRequiredService<ITenantStore>();
        Assert.Equal(typeof(TenantStore), tenantStore.GetType());

        var configuration = await tenantStore.FindAsync("STORETENANT");
        Assert.NotNull(configuration);
        Assert.Equal(tenantId, configuration!.Id);
        Assert.Equal(
            "Server=.;Database=StoreTenant;Trusted_Connection=True",
            configuration!.ConnectionStrings!["Default"]
        );

        var tenantList = await tenantStore.GetListAsync(includeDetails: true);
        Assert.Contains(
            tenantList,
            x => x.Id == tenantId && x.ConnectionStrings!["Default"] == "Server=.;Database=StoreTenant;Trusted_Connection=True"
        );

        var principalAccessor =
            app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                await tenantAppService.UpdateDefaultConnectionStringAsync(
                    tenantId,
                    "Server=.;Database=StoreTenant2;Trusted_Connection=True"
                );
            });
        }

        configuration = await tenantStore.FindAsync("STORETENANT");
        Assert.NotNull(configuration);
        Assert.Equal(
            "Server=.;Database=StoreTenant2;Trusted_Connection=True",
            configuration!.ConnectionStrings!["Default"]
        );

        var resolver = app.ServiceProvider.GetRequiredService<IConnectionStringResolver>();
        Assert.Equal(typeof(MultiTenantConnectionStringResolver), resolver.GetType());

        var currentTenant = app.ServiceProvider.GetRequiredService<ICurrentTenant>();
        using (currentTenant.Change(tenantId, "StoreTenant"))
        {
            var resolved = await resolver.ResolveAsync("Default");
            Assert.Equal(
                "Server=.;Database=StoreTenant2;Trusted_Connection=True",
                resolved
            );
        }

        using (principalAccessor.Change(CreateAdminPrincipal()))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var tenantAppService = services.GetRequiredService<ITenantAppService>();
                await tenantAppService.DeleteAsync(tenantId);
            });
        }

        Assert.Null(await tenantStore.FindAsync(tenantId));
    }

    [Fact]
    public async Task IdentityDataSeeder_Should_Seed_Tenant_Admin_Idempotently()
    {
        using var app = CreateApp();
        var tenantId = Guid.NewGuid();

        var result = await app.ServiceProvider
            .GetRequiredService<IIdentityDataSeeder>()
            .SeedAsync("tenant@example.com", Password, tenantId, "tenantadmin");

        Assert.True(result.CreatedAdminUser);
        Assert.True(result.CreatedAdminRole);

        var secondResult = await app.ServiceProvider
            .GetRequiredService<IIdentityDataSeeder>()
            .SeedAsync("tenant@example.com", Password, tenantId, "tenantadmin");

        Assert.False(secondResult.CreatedAdminUser);
        Assert.False(secondResult.CreatedAdminRole);

        await WithUnitOfWorkAsync(app, async services =>
        {
            var currentTenant = services.GetRequiredService<ICurrentTenant>();
            using (currentTenant.Change(tenantId))
            {
                var userRepository = services.GetRequiredService<IIdentityUserRepository>();
                var user = await userRepository.FindByNormalizedUserNameAsync("TENANTADMIN");
                Assert.NotNull(user);
                Assert.Equal(tenantId, user!.TenantId);
                Assert.Equal("tenant@example.com", user.Email);
            }
        });
    }
}
