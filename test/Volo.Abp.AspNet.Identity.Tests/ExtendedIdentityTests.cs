using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin.Security;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Owin;
using Volo.Abp.Security.Claims;
using Volo.Abp.SecurityLog;
using Volo.Abp.Uow;
using Xunit;

namespace Volo.Abp.AspNet.Identity.Tests;

public class ExtendedIdentityTests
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
    public async Task ClaimTypeManager_Should_Create_Update_Delete_And_Reject_Duplicates()
    {
        using var app = CreateApp();
        var claimTypeId = Guid.NewGuid();
        var staticClaimTypeId = Guid.NewGuid();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentityClaimTypeManager>();
            var repository = services.GetRequiredService<IIdentityClaimTypeRepository>();

            var claimType = new IdentityClaimType(
                claimTypeId,
                "CustomClaim",
                required: true,
                isStatic: false,
                regex: "^[0-9]+$",
                regexDescription: "Digits only",
                description: "Custom claim type",
                valueType: IdentityClaimValueType.String
            );
            await manager.CreateAsync(claimType);

            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.CreateAsync(
                    new IdentityClaimType(
                        Guid.NewGuid(),
                        "CustomClaim",
                        false,
                        false,
                        null,
                        null,
                        null,
                        IdentityClaimValueType.String
                    )
                )
            );

            var loaded = await repository.GetAsync(claimTypeId);
            Assert.Equal("CustomClaim", loaded.Name);
            Assert.True(loaded.Required);
            Assert.Equal(IdentityClaimValueType.String, loaded.ValueType);
            Assert.Equal(1, await repository.GetCountAsync("Custom"));
            Assert.Single(await repository.GetListByNamesAsync(new[] { "CustomClaim" }));

            loaded.Description = "Updated description";
            await manager.UpdateAsync(loaded);

            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.CreateAsync(
                    new IdentityClaimType(
                        Guid.NewGuid(),
                        "InvalidRegex",
                        false,
                        false,
                        "[",
                        null,
                        null,
                        IdentityClaimValueType.String
                    )
                )
            );

            var staticClaimType = new IdentityClaimType(
                staticClaimTypeId,
                "StaticClaim",
                false,
                true,
                null,
                null,
                null,
                IdentityClaimValueType.String
            );
            await manager.CreateAsync(staticClaimType);
            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.DeleteAsync(staticClaimTypeId)
            );

            await manager.DeleteAsync(claimTypeId);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<IIdentityClaimTypeRepository>();
            Assert.Null(await repository.FindAsync(claimTypeId));
            Assert.NotNull(await repository.FindAsync(staticClaimTypeId));
        });
    }

    [Fact]
    public async Task OrganizationUnitManager_Should_Manage_Hierarchy_Members_And_Roles()
    {
        using var app = CreateApp();
        var rootId = Guid.NewGuid();
        var child1Id = Guid.NewGuid();
        var child2Id = Guid.NewGuid();
        var grandchildId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<OrganizationUnitManager>();
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var roleManager = services.GetRequiredService<IdentityRoleManager>();

            var root = new OrganizationUnit(rootId, "HQ");
            var child1 = new OrganizationUnit(child1Id, "Engineering", rootId);
            var child2 = new OrganizationUnit(child2Id, "Operations", rootId);
            var grandchild = new OrganizationUnit(grandchildId, "Platform", child1Id);
            await manager.CreateAsync(root);
            await manager.CreateAsync(child1);
            await manager.CreateAsync(child2);
            await manager.CreateAsync(grandchild);

            Assert.Equal("00001", root.Code);
            Assert.Equal("00001.00001", child1.Code);
            Assert.Equal("00001.00002", child2.Code);
            Assert.Equal("00001.00001.00001", grandchild.Code);

            await manager.MoveAsync(child2Id, child1Id);
            Assert.Equal("00001.00001.00002", child2.Code);

            var role = new IdentityRole(roleId, "ou-reader");
            (await roleManager.CreateAsync(role)).Check();
            await manager.AddRoleToOrganizationUnitAsync(role, root);
            await manager.AddRoleToOrganizationUnitAsync(role, root);

            var user = await CreateUserAsync(services, "ouuser", "ouuser@example.com");
            userId = user.Id;
            await userManager.AddToOrganizationUnitAsync(user, root);
            await userManager.AddToOrganizationUnitAsync(user, root);
            Assert.True(await userManager.IsInOrganizationUnitAsync(user, root));
            Assert.True(await manager.IsInOrganizationUnitAsync(user, root));

            var roles = await services
                .GetRequiredService<IOrganizationUnitRepository>()
                .GetRolesAsync(root);
            Assert.Contains(roles, x => x.Id == roleId);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<OrganizationUnitManager>();
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var repository = services.GetRequiredService<IOrganizationUnitRepository>();

            var root = await repository.GetAsync(rootId);
            var user = await userManager.GetByIdAsync(userId);
            var members = await repository.GetMembersAsync(root);
            Assert.Contains(members, x => x.Id == userId);
            Assert.Equal(1, await repository.GetMembersCountAsync(root));
            Assert.Equal(1, await repository.GetRolesCountAsync(root));

            var units = await userManager.GetOrganizationUnitsAsync(user);
            Assert.Contains(units, x => x.Id == rootId);

            await manager.RemoveRoleFromOrganizationUnitAsync(roleId, rootId);
            Assert.Equal(0, await repository.GetRolesCountAsync(root));

            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.DeleteAsync(rootId)
            );

            await userManager.SetOrganizationUnitsAsync(user, new[] { child1Id });
            Assert.False(await userManager.IsInOrganizationUnitAsync(user, root));
            Assert.True(await userManager.IsInOrganizationUnitAsync(user.Id, child1Id));

            await manager.DeleteAsync(grandchildId);
            await manager.DeleteAsync(child2Id);
            await manager.DeleteAsync(child1Id);
            await manager.DeleteAsync(rootId);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<IOrganizationUnitRepository>();
            Assert.Empty(await repository.GetListAsync());
        });
    }

    [Fact]
    public async Task SecurityLog_Should_Be_Written_For_Manager_And_Login_Failures()
    {
        using var app = CreateApp();

        await WithUnitOfWorkAsync(app, async services =>
        {
            await CreateUserAsync(services, "loguser", "loguser@example.com");
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var securityLogManager = services.GetRequiredService<IdentitySecurityLogManager>();
            await securityLogManager.SaveAsync(
                new IdentitySecurityLogContext
                {
                    Action = "CustomAction",
                    Identity = "external-user",
                    UserName = "loguser",
                    ClientId = "test-client"
                }.WithProperty("CustomProperty", "CustomValue")
            );
        });

        var loginManager = app.ServiceProvider.GetRequiredService<IdentityLogInManager>();
        var failedLogin = await loginManager.LoginAsync("loguser", "wrong-password");
        Assert.Equal(IdentityLoginResultType.InvalidPassword, failedLogin.Result);

        await WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<IIdentitySecurityLogRepository>();
            var logs = await repository.GetListAsync(action: "CustomAction");
            var log = Assert.Single(logs);
            Assert.Equal("external-user", log.Identity);
            Assert.Equal("loguser", log.UserName);
            Assert.Equal("test-client", log.ClientId);
            Assert.Contains("CustomValue", log.ExtraPropertiesJson);
            Assert.NotEqual(default, log.CreationTime);

            var failedLogs = await repository.GetListAsync(
                action: IdentitySecurityLogActionConsts.LoginInvalidUserNameOrPassword
            );
            var failedLog = Assert.Single(
                failedLogs,
                x => x.UserName == "loguser"
            );
            Assert.NotEqual(default, failedLog.CreationTime);
        });
    }

    [Fact]
    public async Task SessionManager_And_Checker_Should_Manage_Sessions()
    {
        using var app = CreateApp();
        var userId = Guid.NewGuid();
        var sessionId = string.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentitySessionManager>();
            var checker = services.GetRequiredService<IIdentitySessionChecker>();
            var repository = services.GetRequiredService<IIdentitySessionRepository>();

            var session = await manager.CreateAsync(
                userId,
                IdentitySessionDevices.Web,
                "Windows Chrome",
                "client-1",
                new[] { "127.0.0.1" },
                null
            );
            sessionId = session.SessionId;

            Assert.True(await repository.ExistAsync(sessionId));
            Assert.True(await repository.ExistAsync(session.Id));
            Assert.True(await checker.IsValidAsync(sessionId));
            Assert.NotNull(session.LastAccessed);
            Assert.Equal(new[] { "127.0.0.1" }, session.GetIpAddresses().ToArray());

            var loaded = await repository.FindAsync(sessionId);
            Assert.NotNull(loaded);
            Assert.Equal("Windows Chrome", loaded!.DeviceInfo);

            await manager.UpdateLastAccessedAsync(sessionId, new DateTime(2030, 1, 1));
            loaded = await repository.FindAsync(sessionId);
            Assert.Equal(new DateTime(2030, 1, 1), loaded!.LastAccessed);

            var list = await manager.GetListAsync(userId: userId, device: IdentitySessionDevices.Web);
            Assert.Single(list);
            Assert.Equal(1, await manager.GetCountAsync(userId: userId));
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentitySessionManager>();
            var checker = services.GetRequiredService<IIdentitySessionChecker>();

            await manager.DeleteAsync(sessionId);
            Assert.False(await checker.IsValidAsync(sessionId));
        });
    }

    [Fact]
    public async Task LinkUserManager_Should_Link_Unlink_And_List_Users()
    {
        using var app = CreateApp();
        var source = new IdentityLinkUserInfo(Guid.NewGuid(), null);
        var target = new IdentityLinkUserInfo(Guid.NewGuid(), Guid.NewGuid());

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentityLinkUserManager>();
            Assert.False(await manager.IsLinkedAsync(source, target));

            await manager.LinkAsync(source, target);
            await manager.LinkAsync(source, target);

            Assert.True(await manager.IsLinkedAsync(source, target));
            Assert.True(await manager.IsLinkedAsync(target, source));

            var links = await manager.GetListAsync(source);
            Assert.Single(links);
            var link = links[0];
            Assert.Equal(source.UserId, link.SourceUserId);
            Assert.Equal(target.TenantId, link.TargetTenantId);

            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.LinkAsync(source, source)
            );

            await manager.UnlinkAsync(target, source);
            Assert.False(await manager.IsLinkedAsync(source, target));
            Assert.Empty(await manager.GetListAsync(source));
        });
    }

    [Fact]
    public async Task DelegationManager_Should_Create_Find_List_And_Delete_Delegations()
    {
        using var app = CreateApp();
        var sourceUserId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        var startTime = DateTime.Now.AddHours(-1);
        var endTime = DateTime.Now.AddHours(1);
        var delegationId = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentityUserDelegationManager>();

            await manager.DelegateNewUserAsync(
                sourceUserId,
                targetUserId,
                startTime,
                endTime
            );

            var active = await manager.GetActiveDelegationsAsync(sourceUserId);
            var delegation = Assert.Single(active);
            delegationId = delegation.Id;
            Assert.Equal(sourceUserId, delegation.SourceUserId);
            Assert.Equal(targetUserId, delegation.TargetUserId);
            Assert.NotNull(await manager.FindActiveDelegationByIdAsync(delegationId));

            var list = await manager.GetListAsync(sourceUserId, targetUserId);
            Assert.Single(list);

            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.DelegateNewUserAsync(sourceUserId, targetUserId, endTime, startTime)
            );
            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.DelegateNewUserAsync(sourceUserId, sourceUserId, startTime, endTime)
            );
            await Assert.ThrowsAsync<UserFriendlyException>(async () =>
                await manager.DeleteDelegationAsync(delegationId, Guid.NewGuid())
            );

            await manager.DeleteDelegationAsync(delegationId, sourceUserId);
            Assert.Empty(await manager.GetActiveDelegationsAsync(sourceUserId));
        });
    }

    [Fact]
    public async Task UserToken_Should_Persist_Through_Manager_And_UserManager()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var user = await CreateUserAsync(services, "tokenuser", "token@example.com");
            userId = user.Id;
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var tokenManager = services.GetRequiredService<IdentityUserTokenManager>();

            await userManager.SetTokenAsync(user, "TestProvider", "AccessToken", "token-value");
            Assert.Equal(
                "token-value",
                await userManager.GetTokenAsync(user, "TestProvider", "AccessToken")
            );
            Assert.Single(await userManager.GetTokensAsync(user));

            await tokenManager.SetAsync(user.Id, "OtherProvider", "RefreshToken", "refresh-value");
            Assert.Equal(
                "refresh-value",
                await tokenManager.GetValueAsync(user.Id, "OtherProvider", "RefreshToken")
            );

            await userManager.SetTokenAsync(user, "TestProvider", "AccessToken", "updated-value");
            Assert.Equal(
                "updated-value",
                await userManager.GetTokenAsync(user, "TestProvider", "AccessToken")
            );

            await userManager.RemoveTokenAsync(user, "TestProvider", "AccessToken");
            Assert.Null(
                await userManager.GetTokenAsync(user, "TestProvider", "AccessToken")
            );
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var tokenManager = services.GetRequiredService<IdentityUserTokenManager>();
            Assert.Single(await tokenManager.GetListAsync(userId));
            await tokenManager.RemoveAllAsync(userId);
            Assert.Empty(await tokenManager.GetListAsync(userId));
        });
    }

    [Fact]
    public async Task Passkey_Should_Persist_Through_Manager_And_UserManager()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;
        var credentialId = new byte[] { 1, 2, 3, 4 };
        var passkeyData = new IdentityPasskeyData
        {
            Name = "Laptop",
            CreatedAt = DateTimeOffset.UtcNow,
            SignCount = 1,
            IsUserVerified = true,
            Transports = new[] { "internal" }
        };

        await WithUnitOfWorkAsync(app, async services =>
        {
            var user = await CreateUserAsync(services, "passkeyuser", "passkey@example.com");
            userId = user.Id;
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var passkeyManager = services.GetRequiredService<IdentityUserPasskeyManager>();

            await userManager.AddOrUpdatePasskeyAsync(user, credentialId, passkeyData);
            Assert.Single(await userManager.GetPasskeysAsync(user));
            var foundUser = await userManager.FindByPasskeyIdAsync(credentialId);
            Assert.NotNull(foundUser);
            Assert.Equal(userId, foundUser!.Id);

            var passkey = await passkeyManager.FindByCredentialIdAsync(credentialId);
            Assert.NotNull(passkey);
            var loadedData = passkeyManager.GetPasskeyData(passkey!);
            Assert.NotNull(loadedData);
            Assert.Equal("Laptop", loadedData!.Name);
            Assert.Equal((uint)1, loadedData.SignCount);

            passkeyData.SignCount = 2;
            await passkeyManager.AddOrUpdateAsync(userId, credentialId, passkeyData);
            var updated = await passkeyManager.FindByCredentialIdAsync(credentialId);
            Assert.Equal((uint)2, passkeyManager.GetPasskeyData(updated!)!.SignCount);

            await userManager.RemovePasskeyAsync(user, credentialId);
            Assert.Empty(await userManager.GetPasskeysAsync(user));
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var repository = services.GetRequiredService<IIdentityUserPasskeyRepository>();
            Assert.Empty(await repository.GetListAsync(userId));
        });
    }

    [Fact]
    public async Task SignInManager_Should_Create_And_Delete_Session_And_Write_Security_Logs()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;
        var authenticationManager = new FakeAuthenticationManager();

        await WithUnitOfWorkAsync(app, async services =>
        {
            var user = await CreateUserAsync(services, "sessionuser", "session@example.com");
            userId = user.Id;
            var userManager = services.GetRequiredService<IdentityUserManager>();
            var sessionManager = services.GetRequiredService<IdentitySessionManager>();
            var securityLogManager = services.GetRequiredService<IdentitySecurityLogManager>();
            var principalAccessor = services.GetRequiredService<ICurrentPrincipalAccessor>();
            var signInManager = new IdentitySignInManager(
                userManager,
                authenticationManager,
                sessionManager,
                securityLogManager,
                null,
                principalAccessor
            );

            var identity = await userManager.CreateIdentityAsync(
                user,
                DefaultAuthenticationTypes.ApplicationCookie
            );
            await signInManager.SignInWithClaimsAsync(user, false, identity);

            var signedInIdentity = Assert.Single(authenticationManager.SignedInIdentities);
            var sessionId = signedInIdentity.FindFirst(AbpClaimTypes.SessionId)?.Value;
            Assert.False(string.IsNullOrWhiteSpace(sessionId));
            var session = await sessionManager.FindAsync(sessionId!);
            Assert.NotNull(session);
            Assert.Equal(userId, session!.UserId);

            var logRepository = services.GetRequiredService<IIdentitySecurityLogRepository>();
            var loginLogs = await logRepository.GetListAsync(
                action: IdentitySecurityLogActionConsts.LoginSucceeded
            );
            Assert.Contains(loginLogs, x => x.UserName == "sessionuser");

            var principal = new ClaimsPrincipal(signedInIdentity);
            using (principalAccessor.Change(principal))
            {
                await signInManager.SignOutAsync();
            }

            Assert.True(authenticationManager.IsSignedOut);
            Assert.Null(await sessionManager.FindAsync(sessionId!));
            var logoutLogs = await logRepository.GetListAsync(
                action: IdentitySecurityLogActionConsts.Logout
            );
            Assert.Contains(logoutLogs, x => x.UserName == "sessionuser");
        });
    }

    private sealed class FakeAuthenticationManager : IAuthenticationManager
    {
        public ClaimsPrincipal User { get; set; } = new ClaimsPrincipal();

        public AuthenticationResponseChallenge? AuthenticationResponseChallenge { get; set; }

        public AuthenticationResponseGrant? AuthenticationResponseGrant { get; set; }

        public AuthenticationResponseRevoke? AuthenticationResponseRevoke { get; set; }

        public List<ClaimsIdentity> SignedInIdentities { get; } = new List<ClaimsIdentity>();

        public bool IsSignedOut { get; private set; }

        public IEnumerable<AuthenticationDescription> GetAuthenticationTypes()
        {
            return Array.Empty<AuthenticationDescription>();
        }

        public IEnumerable<AuthenticationDescription> GetAuthenticationTypes(
            Func<AuthenticationDescription, bool> predicate
        )
        {
            return Array.Empty<AuthenticationDescription>();
        }

        public Task<AuthenticateResult> AuthenticateAsync(string authenticationType)
        {
            return Task.FromResult<AuthenticateResult>(null!);
        }

        public Task<IEnumerable<AuthenticateResult>> AuthenticateAsync(
            string[] authenticationTypes
        )
        {
            return Task.FromResult<IEnumerable<AuthenticateResult>>(
                Array.Empty<AuthenticateResult>()
            );
        }

        public void Challenge(AuthenticationProperties properties, params string[] authenticationTypes)
        {
        }

        public void Challenge(params string[] authenticationTypes)
        {
        }

        public void SignIn(AuthenticationProperties properties, params ClaimsIdentity[] identities)
        {
            SignedInIdentities.Clear();
            SignedInIdentities.AddRange(identities);
            AuthenticationResponseGrant = new AuthenticationResponseGrant(
                identities.FirstOrDefault()!,
                properties
            );
        }

        public void SignIn(params ClaimsIdentity[] identities)
        {
            SignIn(new AuthenticationProperties(), identities);
        }

        public void SignOut(AuthenticationProperties properties, params string[] authenticationTypes)
        {
            IsSignedOut = true;
        }

        public void SignOut(params string[] authenticationTypes)
        {
            SignOut(new AuthenticationProperties(), authenticationTypes);
        }
    }

    [Fact]
    public async Task PasswordHistories_Should_Record_Created_And_Changed_Passwords()
    {
        using var app = CreateApp();
        var userId = Guid.Empty;

        await WithUnitOfWorkAsync(app, async services =>
        {
            var user = await CreateUserAsync(services, "historyuser", "history@example.com");
            userId = user.Id;
            var userManager = services.GetRequiredService<IdentityUserManager>();

            var histories = await userManager.GetPasswordHistoriesAsync(user);
            var first = Assert.Single(histories);
            Assert.Equal(user.PasswordHash, first.Password);

            (await userManager.ChangePasswordAsync(user, "2q3w4E*")).Check();
            histories = await userManager.GetPasswordHistoriesAsync(user);
            Assert.Equal(2, histories.Count);
            Assert.Contains(histories, x => x.Password == user.PasswordHash);
        });

        await WithUnitOfWorkAsync(app, async services =>
        {
            var manager = services.GetRequiredService<IdentityUserPasswordHistoryManager>();
            var histories = await manager.GetListAsync(userId);
            Assert.Equal(2, histories.Count);
            var latest = histories.First();
            Assert.True(
                await manager.IsPasswordUsedBeforeAsync(userId, latest.Password)
            );
            await manager.AddAsync(userId, latest.Password);
            Assert.Equal(2, (await manager.GetListAsync(userId)).Count);
        });
    }
}
