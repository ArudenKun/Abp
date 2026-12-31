using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Owin;
using Volo.Abp.ObjectExtending;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

internal static class TestIdentityResultExtensions
{
    public static void Check(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = result.Errors != null && result.Errors.Any()
                ? string.Join(" ", result.Errors)
                : "Identity operation failed.";
            throw new Exception(errors);
        }
    }
}

public class IdentityTests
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

    private static async Task<IdentityUser> CreateUserAsync(
        IServiceProvider services,
        string userName,
        string email,
        string password = Password,
        bool lockoutEnabled = true,
        params string[] roles
    )
    {
        var userManager = services.GetRequiredService<IdentityUserManager>();
        var user = new IdentityUser(Guid.NewGuid(), userName, email)
        {
            Name = userName,
            Surname = "User"
        };

        (await userManager.CreateAsync(user, password)).Check();
        (await userManager.SetLockoutEnabledAsync(user.Id, lockoutEnabled)).Check();

        foreach (var roleName in roles)
        {
            (await userManager.AddToRoleAsync(user.Id, roleName)).Check();
        }

        return user;
    }

    [Fact]
    public async Task UserManager_Should_Create_User_With_Hashed_Password_And_Login_By_Username_Or_Email()
    {
        using var app = CreateApp();

        IdentityUser admin = null!;
        await WithUnitOfWorkAsync(app, async services =>
        {
            var roleManager = services.GetRequiredService<IdentityRoleManager>();
            var adminRole = new IdentityRole(Guid.NewGuid(), "admin") { IsStatic = true };
            (await roleManager.CreateAsync(adminRole)).Check();

            admin = await CreateUserAsync(services, "admin", "admin@abp.io", roles: "admin");
        });

        var userManager = app.ServiceProvider.GetRequiredService<IdentityUserManager>();
        var stored = await userManager.FindByNameAsync("admin");
        Assert.NotNull(stored);
        Assert.NotEqual(Password, stored!.PasswordHash);
        Assert.True(await userManager.CheckPasswordAsync(stored, Password));
        Assert.False(await userManager.CheckPasswordAsync(stored, "wrong-password"));

        var loginManager = app.ServiceProvider.GetRequiredService<IdentityLogInManager>();

        var byUserName = await loginManager.LoginAsync("admin", Password);
        Assert.Equal(IdentityLoginResultType.Success, byUserName.Result);
        Assert.NotNull(byUserName.Identity);
        Assert.True(byUserName.Identity!.IsAuthenticated);
        Assert.Equal(admin.Id.ToString(), byUserName.Identity.FindFirst(AbpClaimTypes.UserId)!.Value);
        Assert.Contains(byUserName.Identity.FindAll(AbpClaimTypes.Role), claim => claim.Value == "admin");

        var byEmail = await loginManager.LoginAsync("admin@abp.io", Password);
        Assert.Equal(IdentityLoginResultType.Success, byEmail.Result);

        var invalid = await loginManager.LoginAsync("admin", "wrong-password");
        Assert.Equal(IdentityLoginResultType.InvalidPassword, invalid.Result);
    }

    [Fact]
    public async Task Login_Should_Lockout_After_Failed_Attempts_And_Reject_Inactive_Users()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            await CreateUserAsync(services, "locked", "locked@example.com");
            var inactive = await CreateUserAsync(services, "inactive", "inactive@example.com");
            var userManager = services.GetRequiredService<IdentityUserManager>();
            inactive.SetIsActive(false);
            (await userManager.UpdateAsync(inactive)).Check();
        });

        var loginManager = app.ServiceProvider.GetRequiredService<IdentityLogInManager>();

        IdentityLoginResult last = null!;
        for (var i = 0; i < 5; i++)
        {
            last = await loginManager.LoginAsync("locked", "wrong-password");
        }

        Assert.Equal(IdentityLoginResultType.LockedOut, last.Result);

        var whileLocked = await loginManager.LoginAsync("locked", Password);
        Assert.Equal(IdentityLoginResultType.LockedOut, whileLocked.Result);

        var inactiveResult = await loginManager.LoginAsync("inactive", Password);
        Assert.Equal(IdentityLoginResultType.UserIsNotActive, inactiveResult.Result);
    }

    [Fact]
    public async Task User_And_Role_ExtraProperties_Should_Persist_Through_Json_Column()
    {
        ObjectExtensionManager.Instance.AddOrUpdateProperty<IdentityUser, string>("EmployeeNo");
        ObjectExtensionManager.Instance.AddOrUpdateProperty<IdentityRole, int>("Rank");

        using var app = CreateApp();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var roleManager = services.GetRequiredService<IdentityRoleManager>();

            var role = new IdentityRole(roleId, "staff");
            role.ExtraProperties["Rank"] = 3;
            (await roleManager.CreateAsync(role)).Check();

            var user = new IdentityUser(userId, "jane", "jane@example.com");
            user.ExtraProperties["EmployeeNo"] = "E-100";
            (await userManager.CreateAsync(user, Password)).Check();
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var loadedUser = await services.GetRequiredService<IdentityUserManager>().GetByIdAsync(userId);
            var loadedRole = await services.GetRequiredService<IdentityRoleManager>().GetByIdAsync(roleId);

            Assert.Equal("E-100", loadedUser.GetProperty<string>("EmployeeNo"));
            Assert.Equal(3, loadedRole.GetProperty<int>("Rank"));
            Assert.False(string.IsNullOrWhiteSpace(loadedUser.ExtraPropertiesJson));
            Assert.False(string.IsNullOrWhiteSpace(loadedRole.ExtraPropertiesJson));
        });
    }

    [Fact]
    public async Task UserManager_Should_Protect_Admin_And_Reject_Duplicates()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var admin = await CreateUserAsync(services, "admin", "admin@abp.io");
            await CreateUserAsync(services, "other", "other@example.com");

            admin.UserName = "root";
            var renameResult = await userManager.UpdateAsync(admin);
            Assert.False(renameResult.Succeeded);
            Assert.Contains(renameResult.Errors, error => error.Contains("admin", StringComparison.OrdinalIgnoreCase));

            var deleteResult = await userManager.DeleteAsync(admin);
            Assert.False(deleteResult.Succeeded);

            var duplicateName = new IdentityUser(Guid.NewGuid(), "other", "unique@example.com");
            var duplicateNameResult = await userManager.CreateAsync(duplicateName, Password);
            Assert.False(duplicateNameResult.Succeeded);

            var duplicateEmail = new IdentityUser(Guid.NewGuid(), "unique", "other@example.com");
            var duplicateEmailResult = await userManager.CreateAsync(duplicateEmail, Password);
            Assert.False(duplicateEmailResult.Succeeded);
        });
    }

    [Fact]
    public async Task RoleManager_Should_Protect_Static_Roles_And_Reject_Duplicates()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var roleManager = services.GetRequiredService<IdentityRoleManager>();
            var adminRole = new IdentityRole(Guid.NewGuid(), "admin") { IsStatic = true };
            (await roleManager.CreateAsync(adminRole)).Check();

            var deleteResult = await roleManager.DeleteAsync(adminRole);
            Assert.False(deleteResult.Succeeded);

            var originalName = adminRole.Name;
            adminRole.ChangeName("superadmin");
            var renameResult = await roleManager.UpdateAsync(adminRole);
            Assert.False(renameResult.Succeeded);
            Assert.Equal("superadmin", adminRole.Name);
            adminRole.ChangeName(originalName);

            var duplicate = new IdentityRole(Guid.NewGuid(), "ADMIN");
            var duplicateResult = await roleManager.CreateAsync(duplicate);
            Assert.False(duplicateResult.Succeeded);

            var dynamicRole = new IdentityRole(Guid.NewGuid(), "reader");
            (await roleManager.CreateAsync(dynamicRole)).Check();
            (await roleManager.DeleteAsync(dynamicRole)).Check();
        });
    }

    [Fact]
    public async Task PermissionStore_Should_Grant_And_Revoke_Role_Permissions()
    {
        using var app = CreateApp();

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

        var checker = app.ServiceProvider.GetRequiredService<IPermissionChecker>();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var principal = new ClaimsPrincipal(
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

        using (principalAccessor.Change(principal))
        {
            Assert.True(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));
            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Roles.Default));
            Assert.True(await checker.IsGrantedAsync(TestPermissionDefinitionProvider.TestPermission) == false);
        }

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

        using (principalAccessor.Change(principal))
        {
            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));
        }
    }

    [Fact]
    public async Task PermissionStore_Should_Grant_User_Specific_Permission()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<IPermissionGrantRepository>();
            await repository.InsertAsync(
                new PermissionGrant(
                    Guid.NewGuid(),
                    IdentityPermissions.Roles.Default,
                    UserPermissionValueProvider.ProviderName,
                    userId.ToString()
                )
            );
        });

        var checker = app.ServiceProvider.GetRequiredService<IPermissionChecker>();
        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, userId.ToString()),
                    new Claim(AbpClaimTypes.UserName, "granted-user")
                },
                "TestAuth"
            )
        );

        using (principalAccessor.Change(principal))
        {
            Assert.True(await checker.IsGrantedAsync(IdentityPermissions.Roles.Default));
            Assert.False(await checker.IsGrantedAsync(IdentityPermissions.Users.Default));
        }
    }

    [Fact]
    public async Task PermissionAppService_Should_Get_And_Update_Grants()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();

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
                    IdentityPermissions.Users.Default,
                    RolePermissionValueProvider.ProviderName,
                    "admin"
                )
            );
        });

        var principalAccessor = app.ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>();
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(AbpClaimTypes.UserId, userId.ToString()),
                    new Claim(AbpClaimTypes.UserName, "admin"),
                    new Claim(AbpClaimTypes.Role, "admin")
                },
                "TestAuth"
            )
        );

        using (principalAccessor.Change(principal))
        {
            var service = app.ServiceProvider.GetRequiredService<IPermissionAppService>();

            var result = await service.GetAsync(RolePermissionValueProvider.ProviderName, "admin");
            var permissions = result.Groups.SelectMany(group => group.Permissions).ToList();
            var permissionSummary = string.Join(
                "; ",
                permissions.Select(p => $"{p.Name}={p.IsGranted}")
            );
            Assert.True(
                permissions.Any(p => p.Name == IdentityPermissions.Users.Default && p.IsGranted),
                permissionSummary
            );
            Assert.True(
                permissions.Any(p => p.Name == IdentityPermissions.Roles.Default && !p.IsGranted),
                permissionSummary
            );
            Assert.True(
                permissions.Any(p => p.Name == TestPermissionDefinitionProvider.TestPermission),
                permissionSummary
            );

            await service.UpdateAsync(
                RolePermissionValueProvider.ProviderName,
                "admin",
                new UpdatePermissionsDto
                {
                    Permissions = new[]
                    {
                        new UpdatePermissionDto { Name = IdentityPermissions.Users.Default, IsGranted = true },
                        new UpdatePermissionDto { Name = IdentityPermissions.Roles.Default, IsGranted = true }
                    }
                }
            );

            var updated = await service.GetAsync(RolePermissionValueProvider.ProviderName, "admin");
            var updatedPermissions = updated.Groups.SelectMany(group => group.Permissions).ToList();
            Assert.Contains(updatedPermissions, p => p.Name == IdentityPermissions.Users.Default && p.IsGranted);
            Assert.Contains(updatedPermissions, p => p.Name == IdentityPermissions.Roles.Default && p.IsGranted);
        }
    }
}
