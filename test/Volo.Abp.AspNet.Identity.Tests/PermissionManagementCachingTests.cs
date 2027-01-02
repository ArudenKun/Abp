using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.DynamicProxy;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class PermissionManagementCachingTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<IdentityTestModule>();
        app.Initialize();
        return app;
    }

    private static async Task WithUnitOfWorkAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Func<IServiceProvider, Task> action)
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    private static ClaimsPrincipal CreatePrincipal(Guid userId, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new Claim(AbpClaimTypes.UserId, userId.ToString()),
            new Claim(AbpClaimTypes.UserName, "jane")
        };
        claims.AddRange(roles.Select(role => new Claim(AbpClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public void PermissionManagementModule_Should_Use_Official_Domain_Services()
    {
        using var app = CreateApp();
        var services = app.ServiceProvider;

        Assert.IsType<PermissionStore>(services.GetRequiredService<IPermissionStore>());
        Assert.IsType<ResourcePermissionStore>(
            services.GetRequiredService<IResourcePermissionStore>()
        );
        Assert.Equal(
            typeof(DynamicPermissionDefinitionStore),
            ProxyHelper.GetUnProxiedType(
                services.GetRequiredService<IDynamicPermissionDefinitionStore>()
            )
        );

        var options = services.GetRequiredService<IOptions<PermissionManagementOptions>>().Value;
        Assert.False(options.SaveStaticPermissionsToDatabase);
        Assert.False(options.IsDynamicPermissionStoreEnabled);
        Assert.Single(
            options.ManagementProviders,
            type => type == typeof(UserPermissionManagementProvider)
        );
        Assert.Single(
            options.ManagementProviders,
            type => type == typeof(RolePermissionManagementProvider)
        );
        Assert.Single(
            options.ResourceManagementProviders,
            type => type == typeof(UserResourcePermissionManagementProvider)
        );
        Assert.Single(
            options.ResourceManagementProviders,
            type => type == typeof(RoleResourcePermissionManagementProvider)
        );
        Assert.Single(
            options.ResourcePermissionProviderKeyLookupServices,
            type => type == typeof(UserResourcePermissionProviderKeyLookupService)
        );
        Assert.Single(
            options.ResourcePermissionProviderKeyLookupServices,
            type => type == typeof(RoleResourcePermissionProviderKeyLookupService)
        );
    }

    [Fact]
    public async Task PermissionStore_Should_Cache_And_Invalidate_On_Grant_Changes()
    {
        using var app = CreateApp();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var checker = app.ServiceProvider.GetRequiredService<IPermissionChecker>();
        var principal = CreatePrincipal(Guid.NewGuid(), "admin");

        using (principalAccessor.Change(principal))
        {
            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));

            await WithUnitOfWorkAsync(app, async services =>
            {
                var repository = services.GetRequiredService<IPermissionGrantRepository>();
                await repository.InsertAsync(
                    new PermissionGrant(
                        Guid.NewGuid(),
                        IdentityPermissions.Users.Default,
                        RolePermissionValueProvider.ProviderName,
                        "admin"
                    )
                );
            });

            Assert.True(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));

            await WithUnitOfWorkAsync(app, async services =>
            {
                var repository = services.GetRequiredService<IPermissionGrantRepository>();
                var grants = await repository.GetListAsync(
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                );
                foreach (var grant in grants)
                {
                    await repository.DeleteAsync(grant);
                }
            });

            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));
        }
    }

    [Fact]
    public async Task PermissionAppService_Update_Should_Invalidate_Cached_Grant()
    {
        using var app = CreateApp();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var checker = app.ServiceProvider.GetRequiredService<IPermissionChecker>();
        var principal = CreatePrincipal(Guid.NewGuid(), "admin");

        using (principalAccessor.Change(principal))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var repository = services.GetRequiredService<IPermissionGrantRepository>();
                await repository.InsertAsync(
                    new PermissionGrant(
                        Guid.NewGuid(),
                        IdentityPermissions.Roles.ManagePermissions,
                        RolePermissionValueProvider.ProviderName,
                        "admin"
                    )
                );
                await repository.InsertAsync(
                    new PermissionGrant(
                        Guid.NewGuid(),
                        IdentityPermissions.Users.ManagePermissions,
                        RolePermissionValueProvider.ProviderName,
                        "admin"
                    )
                );
            });

            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));

            await WithUnitOfWorkAsync(app, async services =>
            {
                var service = services.GetRequiredService<IPermissionAppService>();
                await service.UpdateAsync(
                    RolePermissionValueProvider.ProviderName,
                    "admin",
                    new UpdatePermissionsDto
                    {
                        Permissions = new[]
                        {
                            new UpdatePermissionDto
                            {
                                Name = IdentityPermissions.Users.Default,
                                IsGranted = true
                            }
                        }
                    }
                );
            });

            Assert.True(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));
        }
    }

    [Fact]
    public async Task ResourcePermissionStore_Should_Cache_And_Invalidate_On_Manager_Changes()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();
        var resourceKey = Guid.NewGuid().ToString();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var checker = app.ServiceProvider.GetRequiredService<IResourcePermissionChecker>();
        var principal = CreatePrincipal(userId);

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IResourcePermissionManager>();
            await manager.SetAsync(
                TestPermissionDefinitionProvider.TestResourcePermission,
                TestPermissionDefinitionProvider.TestResourceName,
                resourceKey,
                UserResourcePermissionValueProvider.ProviderName,
                userId.ToString(),
                true
            );
        });

        using (principalAccessor.Change(principal))
        {
            await WithUnitOfWorkAsync(app, async _ =>
            {
                Assert.True(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourcePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        resourceKey
                    )
                );
            });

            await WithUnitOfWorkAsync(app, async services =>
            {
                var manager = services.GetRequiredService<IResourcePermissionManager>();
                await manager.SetAsync(
                    TestPermissionDefinitionProvider.TestResourcePermission,
                    TestPermissionDefinitionProvider.TestResourceName,
                    resourceKey,
                    UserResourcePermissionValueProvider.ProviderName,
                    userId.ToString(),
                    false
                );
            });

            await WithUnitOfWorkAsync(app, async _ =>
            {
                Assert.False(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourcePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        resourceKey
                    )
                );
            });
        }
    }
}
