using System;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;

namespace Volo.Abp.Identity.Owin;

public class IdentityLogInManager
{
    protected IdentityUserManager UserManager { get; }
    protected AbpIdentityOptions Options { get; }

    public IdentityLogInManager(
        IdentityUserManager userManager,
        IOptions<AbpIdentityOptions> options
    )
    {
        UserManager = Check.NotNull(userManager, nameof(userManager));
        Options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual async Task<IdentityLoginResult> LoginAsync(
        string userNameOrEmail,
        string password,
        bool shouldLockout = true
    )
    {
        if (string.IsNullOrWhiteSpace(userNameOrEmail) || string.IsNullOrEmpty(password))
        {
            return new IdentityLoginResult(IdentityLoginResultType.InvalidUserNameOrEmailAddress);
        }

        var user = await UserManager.FindByNameOrEmailAsync(userNameOrEmail);
        if (user == null)
        {
            return new IdentityLoginResult(IdentityLoginResultType.InvalidUserNameOrEmailAddress);
        }

        if (await UserManager.IsLockedOutAsync(user.Id))
        {
            return new IdentityLoginResult(IdentityLoginResultType.LockedOut, user);
        }

        if (!await UserManager.CheckPasswordAsync(user, password))
        {
            if (shouldLockout)
            {
                await UserManager.AccessFailedAsync(user.Id);
                if (await UserManager.IsLockedOutAsync(user.Id))
                {
                    return new IdentityLoginResult(IdentityLoginResultType.LockedOut, user);
                }
            }

            return new IdentityLoginResult(IdentityLoginResultType.InvalidPassword, user);
        }

        await UserManager.ResetAccessFailedCountAsync(user.Id);

        if (!user.IsActive)
        {
            return new IdentityLoginResult(IdentityLoginResultType.UserIsNotActive, user);
        }

        if (Options.IsEmailConfirmationRequiredForLogin && !user.EmailConfirmed)
        {
            return new IdentityLoginResult(IdentityLoginResultType.UserEmailIsNotConfirmed, user);
        }

        var identity = await UserManager.CreateIdentityAsync(
            user,
            DefaultAuthenticationTypes.ApplicationCookie
        );

        return new IdentityLoginResult(IdentityLoginResultType.Success, user, identity);
    }
}
