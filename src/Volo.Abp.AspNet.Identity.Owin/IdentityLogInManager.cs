using System;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Identity;

namespace Volo.Abp.Identity.Owin;

public class IdentityLogInManager
{
    protected IdentityUserManager UserManager { get; }
    protected AbpIdentityOptions Options { get; }
    protected IdentitySecurityLogManager? SecurityLogManager { get; }

    public IdentityLogInManager(
        IdentityUserManager userManager,
        IOptions<AbpIdentityOptions> options,
        IdentitySecurityLogManager? securityLogManager = null
    )
    {
        UserManager = Check.NotNull(userManager, nameof(userManager));
        Options = Check.NotNull(options, nameof(options)).Value;
        SecurityLogManager = securityLogManager;
    }

    public virtual async Task<IdentityLoginResult> LoginAsync(
        string userNameOrEmail,
        string password,
        bool shouldLockout = true
    )
    {
        if (string.IsNullOrWhiteSpace(userNameOrEmail) || string.IsNullOrEmpty(password))
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginInvalidUserName,
                userNameOrEmail
            );
            return new IdentityLoginResult(IdentityLoginResultType.InvalidUserNameOrEmailAddress);
        }

        var user = await UserManager.FindByNameOrEmailAsync(userNameOrEmail);
        if (user == null)
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginInvalidUserName,
                userNameOrEmail
            );
            return new IdentityLoginResult(IdentityLoginResultType.InvalidUserNameOrEmailAddress);
        }

        if (await UserManager.IsLockedOutAsync(user.Id))
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginLockedout,
                user.UserName,
                user.UserName
            );
            return new IdentityLoginResult(IdentityLoginResultType.LockedOut, user);
        }

        if (!await UserManager.CheckPasswordAsync(user, password))
        {
            if (shouldLockout)
            {
                await UserManager.AccessFailedAsync(user.Id);
                if (await UserManager.IsLockedOutAsync(user.Id))
                {
                    await LogSecurityEventAsync(
                        IdentitySecurityLogActionConsts.LoginLockedout,
                        user.UserName,
                        user.UserName
                    );
                    return new IdentityLoginResult(IdentityLoginResultType.LockedOut, user);
                }
            }

            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginInvalidUserNameOrPassword,
                user.UserName,
                user.UserName
            );
            return new IdentityLoginResult(IdentityLoginResultType.InvalidPassword, user);
        }

        await UserManager.ResetAccessFailedCountAsync(user.Id);

        if (!user.IsActive)
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginNotAllowed,
                user.UserName,
                user.UserName
            );
            return new IdentityLoginResult(IdentityLoginResultType.UserIsNotActive, user);
        }

        if (Options.IsEmailConfirmationRequiredForLogin && !user.EmailConfirmed)
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginNotAllowed,
                user.UserName,
                user.UserName
            );
            return new IdentityLoginResult(IdentityLoginResultType.UserEmailIsNotConfirmed, user);
        }

        if (user.TwoFactorEnabled)
        {
            await LogSecurityEventAsync(
                IdentitySecurityLogActionConsts.LoginRequiresTwoFactor,
                user.UserName,
                user.UserName
            );
        }

        var identity = await UserManager.CreateIdentityAsync(
            user,
            DefaultAuthenticationTypes.ApplicationCookie
        );

        await UserManager.UpdateLastSignInTimeAsync(user.Id);

        return new IdentityLoginResult(IdentityLoginResultType.Success, user, identity);
    }

    protected virtual Task LogSecurityEventAsync(
        string action,
        string? identity,
        string? userName = null
    )
    {
        if (SecurityLogManager == null)
        {
            return Task.CompletedTask;
        }

        return SecurityLogManager.SaveAsync(action, identity, userName);
    }
}
