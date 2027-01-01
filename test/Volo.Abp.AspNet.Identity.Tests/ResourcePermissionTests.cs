using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Authorization.Permissions.Resources;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class ResourcePermissionTests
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
        Func<IServiceProvider, Task> action)
    {
        using var scope = app.ServiceProvider.CreateScope();
        var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(new AbpUnitOfWorkOptions { IsTransactional = true });
        await action(scope.ServiceProvider);
        await uow.CompleteAsync();
    }

    private static async Task SeedUsersAndRolesAsync(
        IAbpApplicationWithInternalServiceProvider app,
        Guid userId,
        string bookId)
    {
        await WithUnitOfWorkAsync(app, async services =>
        {
            var roleManager = services.GetRequiredService<IdentityRoleManager>();
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var grantRepository = services.GetRequiredService<IPermissionGrantRepository>();

            var member = new IdentityRole(Guid.NewGuid(), "member");
            var manager = new IdentityRole(Guid.NewGuid(), "manager");
            (await roleManager.CreateAsync(member)).Check();
            (await roleManager.CreateAsync(manager)).Check();

            var user = new IdentityUser(userId, "jane", "jane@example.com");
            (await userManager.CreateAsync(user, Password)).Check();
            (await userManager.AddToRoleAsync(user.Id, "member")).Check();

            await permissionGrantRepositoryInsertManagementGrantAsync(grantRepository);
        });
    }

    private static async Task permissionGrantRepositoryInsertManagementGrantAsync(
        IPermissionGrantRepository repository)
    {
        await repository.InsertAsync(
            new PermissionGrant(
                Guid.NewGuid(),
                TestPermissionDefinitionProvider.TestManagementPermission,
                RolePermissionValueProvider.ProviderName,
                "manager"
            )
        );
        await repository.InsertAsync(
            new PermissionGrant(
                Guid.NewGuid(),
                IdentityPermissions.Roles.ManagePermissions,
                RolePermissionValueProvider.ProviderName,
                "manager"
            )
        );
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
    public async Task Resource_Permission_Checker_Should_Check_User_And_Role_Grants()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();
        var bookId = Guid.NewGuid().ToString();
        await SeedUsersAndRolesAsync(app, userId, bookId);

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IResourcePermissionManager>();
            await manager.SetAsync(
                TestPermissionDefinitionProvider.TestResourcePermission,
                TestPermissionDefinitionProvider.TestResourceName,
                bookId,
                UserResourcePermissionValueProvider.ProviderName,
                userId.ToString(),
                true
            );
        });

        var checker = app.ServiceProvider.GetRequiredService<IResourcePermissionChecker>();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var principal = CreatePrincipal(userId, "member");
        using (principalAccessor.Change(principal))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                Assert.True(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourcePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        bookId
                    )
                );
                Assert.False(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourceDeletePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        bookId
                    )
                );
                Assert.False(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourcePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        "other-book"
                    )
                );
            });
        }

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IResourcePermissionManager>();
            await manager.SetAsync(
                TestPermissionDefinitionProvider.TestResourceDeletePermission,
                TestPermissionDefinitionProvider.TestResourceName,
                bookId,
                RoleResourcePermissionValueProvider.ProviderName,
                "member",
                true
            );
        });

        using (principalAccessor.Change(principal))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                Assert.True(
                    await checker.IsGrantedAsync(
                        TestPermissionDefinitionProvider.TestResourceDeletePermission,
                        TestPermissionDefinitionProvider.TestResourceName,
                        bookId
                    )
                );
            });
        }
    }

    [Fact]
    public async Task Resource_Permission_AppService_Should_Manage_Resource_Permissions()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();
        var bookId = Guid.NewGuid().ToString();
        await SeedUsersAndRolesAsync(app, userId, bookId);

        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var managerPrincipal = CreatePrincipal(Guid.NewGuid(), "manager");
        using (principalAccessor.Change(managerPrincipal))
        {
            await WithUnitOfWorkAsync(app, async services =>
            {
                var service = services.GetRequiredService<IPermissionAppService>();

                var definitions = await service.GetResourceDefinitionsAsync(
                    TestPermissionDefinitionProvider.TestResourceName
                );
                Assert.Contains(
                    definitions.Permissions,
                    permission => permission.Name == TestPermissionDefinitionProvider.TestResourcePermission
                );
                Assert.Contains(
                    definitions.Permissions,
                    permission => permission.Name == TestPermissionDefinitionProvider.TestResourceDeletePermission
                );

                var providers = await service.GetResourceProviderKeyLookupServicesAsync(
                    TestPermissionDefinitionProvider.TestResourceName
                );
                Assert.Contains(
                    providers.Providers,
                    provider => provider.Name == UserResourcePermissionValueProvider.ProviderName
                );
                Assert.Contains(
                    providers.Providers,
                    provider => provider.Name == RoleResourcePermissionValueProvider.ProviderName
                );

                var search = await service.SearchResourceProviderKeyAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    UserResourcePermissionValueProvider.ProviderName,
                    "jane",
                    1
                );
                Assert.Contains(
                    search.Keys,
                    key => key.ProviderKey == userId.ToString() && key.ProviderDisplayName == "jane"
                );

                await service.UpdateResourceAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    bookId,
                    new UpdateResourcePermissionsDto
                    {
                        ProviderName = UserResourcePermissionValueProvider.ProviderName,
                        ProviderKey = userId.ToString(),
                        Permissions = new List<string>
                        {
                            TestPermissionDefinitionProvider.TestResourcePermission
                        }
                    }
                );

                var byProvider = await service.GetResourceByProviderAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    bookId,
                    UserResourcePermissionValueProvider.ProviderName,
                    userId.ToString()
                );
                Assert.Contains(
                    byProvider.Permissions,
                    permission =>
                        permission.Name == TestPermissionDefinitionProvider.TestResourcePermission &&
                        permission.IsGranted
                );
                Assert.Contains(
                    byProvider.Permissions,
                    permission =>
                        permission.Name == TestPermissionDefinitionProvider.TestResourceDeletePermission &&
                        !permission.IsGranted
                );

                var all = await service.GetResourceAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    bookId
                );
                var grant = Assert.Single(all.Permissions);
                Assert.Equal(UserResourcePermissionValueProvider.ProviderName, grant.ProviderName);
                Assert.Equal(userId.ToString(), grant.ProviderKey);
                Assert.Contains(
                    grant.Permissions,
                    permission => permission.Name == TestPermissionDefinitionProvider.TestResourcePermission
                );

                await service.DeleteResourceAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    bookId,
                    UserResourcePermissionValueProvider.ProviderName,
                    userId.ToString()
                );

                var afterDelete = await service.GetResourceAsync(
                    TestPermissionDefinitionProvider.TestResourceName,
                    bookId
                );
                Assert.Empty(afterDelete.Permissions);
            });
        }
    }
}
