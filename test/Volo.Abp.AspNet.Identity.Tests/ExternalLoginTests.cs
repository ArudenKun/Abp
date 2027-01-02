using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class ExternalLoginTests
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
        string email
    )
    {
        var userManager = services.GetRequiredService<IdentityUserManager>();
        var user = new IdentityUser(Guid.NewGuid(), userName, email);
        (await userManager.CreateAsync(user, Password)).Check();
        return user;
    }

    [Fact]
    public async Task UserManager_Should_Link_Find_Get_And_Remove_External_Logins()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;
        var login = new UserLoginInfo("CompanySso", "subject-123");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var user = await CreateUserAsync(services, "ssouser", "sso-user@example.com");
            userId = user.Id;

            Assert.True(userManager.SupportsUserLogin);
            (await userManager.AddLoginAsync(user, login)).Check();

            var otherUser = await CreateUserAsync(services, "otheruser", "other@example.com");
            var duplicateResult = await userManager.AddLoginAsync(otherUser, login);
            Assert.False(duplicateResult.Succeeded);

            var found = await userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey);
            Assert.NotNull(found);
            Assert.Equal(userId, found!.Id);

            var logins = await userManager.GetLoginsAsync(user);
            var storedLogin = Assert.Single(logins);
            Assert.Equal(login.LoginProvider, storedLogin.LoginProvider);
            Assert.Equal(login.ProviderKey, storedLogin.ProviderKey);

            var loginRepository = services.GetRequiredService<IRepository<IdentityUserLogin>>();
            var stored = await loginRepository.FirstOrDefaultAsync(
                x => x.UserId == userId &&
                     x.LoginProvider == login.LoginProvider &&
                     x.ProviderKey == login.ProviderKey
            );
            Assert.NotNull(stored);
            Assert.Equal(login.LoginProvider, stored!.ProviderDisplayName);

            var duplicateForSameUser = await userManager.AddLoginAsync(user, login);
            Assert.False(duplicateForSameUser.Succeeded);
            Assert.Equal(1, await loginRepository.GetCountAsync());
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var found = await userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey);
            Assert.NotNull(found);
            Assert.Equal(userId, found!.Id);

            (await userManager.RemoveLoginAsync(found, login)).Check();
            Assert.Null(await userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey));
            Assert.Empty(await userManager.GetLoginsAsync(found));
        });
    }

    [Fact]
    public async Task Deleting_User_Should_Delete_External_Logins()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;
        var login = new UserLoginInfo("CompanySso", "subject-456");

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var user = await CreateUserAsync(services, "deletesouser", "delete-sso@example.com");
            userId = user.Id;

            (await userManager.AddLoginAsync(user, login)).Check();
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var user = await userManager.GetByIdAsync(userId);
            (await userManager.DeleteAsync(user)).Check();

            Assert.Null(await userManager.FindByLoginAsync(login.LoginProvider, login.ProviderKey));
            var loginRepository = services.GetRequiredService<IRepository<IdentityUserLogin>>();
            Assert.Equal(0, await loginRepository.GetCountAsync());
        });
    }
}
