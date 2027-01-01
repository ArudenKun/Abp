using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class DynamicClaimsTests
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

    private static ClaimsPrincipal CreateLegacyPrincipal(
        IdentityUser user,
        string? userName = null,
        string? email = null,
        params string[] roles)
    {
        var claims = new[]
        {
            new Claim(AbpClaimTypes.UserId, user.Id.ToString()),
            new Claim(AbpClaimTypes.UserName, userName ?? user.UserName),
            new Claim(AbpClaimTypes.Email, email ?? user.Email)
        }.Concat(roles.Select(role => new Claim(AbpClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Fact]
    public async Task Dynamic_Claims_Should_Refresh_User_And_Role_Changes()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;
        var roleId = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var roleManager = services.GetRequiredService<IdentityRoleManager>();
            var userManager = services.GetRequiredService<IdentityUserManager>();

            var editor = new IdentityRole(Guid.NewGuid(), "editor");
            var reader = new IdentityRole(Guid.NewGuid(), "reader");
            (await roleManager.CreateAsync(editor)).Check();
            (await roleManager.CreateAsync(reader)).Check();
            roleId = reader.Id;

            var user = new IdentityUser(Guid.NewGuid(), "john", "john@example.com")
            {
                Name = "John",
                Surname = "Doe"
            };
            (await userManager.CreateAsync(user, Password)).Check();
            (await userManager.AddToRoleAsync(user.Id, "editor")).Check();
            userId = user.Id;
        });

        var claimsPrincipalFactory = app.ServiceProvider.GetRequiredService<IAbpClaimsPrincipalFactory>();
        var initialPrincipal = CreateLegacyPrincipal(
            new IdentityUser(userId, "john", "john@example.com"),
            roles: "editor"
        );

        var dynamicPrincipal = await claimsPrincipalFactory.CreateDynamicAsync(initialPrincipal);
        Assert.Equal("john", dynamicPrincipal.FindFirst(AbpClaimTypes.UserName)?.Value);
        Assert.Contains(
            dynamicPrincipal.FindAll(AbpClaimTypes.Role),
            claim => claim.Value == "editor"
        );

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var user = await userManager.GetByIdAsync(userId);

            (await userManager.UpdateAsync(user)).Check();
            (await userManager.SetUserNameAsync(user, "johnny")).Check();
            (await userManager.SetEmailAsync(user, "johnny@example.com")).Check();
            (await userManager.SetRolesAsync(user, new[] { "reader" })).Check();
        });

        dynamicPrincipal = await claimsPrincipalFactory.CreateDynamicAsync(initialPrincipal);
        Assert.Equal("johnny", dynamicPrincipal.FindFirst(AbpClaimTypes.UserName)?.Value);
        Assert.Equal(
            "johnny@example.com",
            dynamicPrincipal.FindFirst(AbpClaimTypes.Email)?.Value
        );
        Assert.DoesNotContain(
            dynamicPrincipal.FindAll(AbpClaimTypes.Role),
            claim => claim.Value == "editor"
        );
        Assert.Contains(
            dynamicPrincipal.FindAll(AbpClaimTypes.Role),
            claim => claim.Value == "reader"
        );

        await WithUnitOfWorkAsync(app, async services =>
        {
            var roleManager = services.GetRequiredService<IdentityRoleManager>();
            var role = await roleManager.GetByIdAsync(roleId);
            role.ChangeName("renamed-reader");
            (await roleManager.UpdateAsync(role)).Check();
        });

        dynamicPrincipal = await claimsPrincipalFactory.CreateDynamicAsync(initialPrincipal);
        Assert.DoesNotContain(
            dynamicPrincipal.FindAll(AbpClaimTypes.Role),
            claim => claim.Value == "reader"
        );
        Assert.Contains(
            dynamicPrincipal.FindAll(AbpClaimTypes.Role),
            claim => claim.Value == "renamed-reader"
        );

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var user = await userManager.GetByIdAsync(userId);
            (await userManager.DeleteAsync(user)).Check();
        });

        dynamicPrincipal = await claimsPrincipalFactory.CreateDynamicAsync(initialPrincipal);
        Assert.False(dynamicPrincipal.Identity?.IsAuthenticated ?? false);
    }
}
