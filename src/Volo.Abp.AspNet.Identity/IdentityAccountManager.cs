using System;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Domain.Entities;

namespace Volo.Abp.Identity;

public class IdentityAccountManager
{
    protected IdentityUserManager UserManager { get; }
    protected AbpIdentityOptions Options { get; }

    public IdentityAccountManager(
        IdentityUserManager userManager,
        IOptions<AbpIdentityOptions> options
    )
    {
        UserManager = Check.NotNull(userManager, nameof(userManager));
        Options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual async Task<IdentityResult> RegisterAsync(
        string userName,
        string email,
        string password,
        string? name = null,
        string? surname = null
    )
    {
        if (!Options.IsSelfRegistrationEnabled)
        {
            return IdentityResult.Failed("Self registration is disabled.");
        }

        var user = new IdentityUser(Guid.NewGuid(), userName, email)
        {
            Name = name?.Trim() ?? string.Empty,
            Surname = surname?.Trim() ?? string.Empty
        };

        var result = await UserManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return result;
        }

        if (Options.UserLockoutEnabledByDefault)
        {
            await UserManager.SetLockoutEnabledAsync(user, true);
        }

        return result;
    }

    public virtual Task<IdentityUser?> FindByNameOrEmailAsync(string userNameOrEmail)
    {
        return UserManager.FindByNameOrEmailAsync(userNameOrEmail);
    }

    public virtual async Task<IdentityUser?> FindByIdAsync(Guid userId)
    {
        return await UserManager.FindByIdAsync(userId);
    }

    public virtual async Task<string> GenerateEmailConfirmationTokenAsync(Guid userId)
    {
        var user = await GetUserOrThrowAsync(userId);
        return await UserManager.GenerateEmailConfirmationTokenAsync(user.Id);
    }

    public virtual async Task<IdentityResult> ConfirmEmailAsync(Guid userId, string token)
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed("User not found.");
        }

        return await UserManager.ConfirmEmailAsync(user.Id, token);
    }

    public virtual async Task<string> GeneratePasswordResetTokenAsync(Guid userId)
    {
        var user = await GetUserOrThrowAsync(userId);
        return await UserManager.GeneratePasswordResetTokenAsync(user.Id);
    }

    public virtual async Task<IdentityResult> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword
    )
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed("Invalid password reset request.");
        }

        return await UserManager.ResetPasswordAsync(user.Id, token, newPassword);
    }

    public virtual async Task<IdentityResult> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword
    )
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed("User not found.");
        }

        if (!await UserManager.CheckPasswordAsync(user, currentPassword))
        {
            return IdentityResult.Failed("Current password is incorrect.");
        }

        return await UserManager.ChangePasswordAsync(user, newPassword);
    }

    public virtual async Task<IdentityProfileUpdateResult> UpdateProfileAsync(
        Guid userId,
        string name,
        string surname,
        string email
    )
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityProfileUpdateResult.Failed("User not found.");
        }

        var emailChanged = !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase);
        if (emailChanged)
        {
            var emailResult = await UserManager.SetEmailAsync(user, email);
            if (!emailResult.Succeeded)
            {
                return IdentityProfileUpdateResult.Failed(emailResult);
            }
        }

        user.Name = name?.Trim() ?? string.Empty;
        user.Surname = surname?.Trim() ?? string.Empty;

        var result = await UserManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return IdentityProfileUpdateResult.Failed(result);
        }

        string? confirmationToken = null;
        if (emailChanged)
        {
            confirmationToken = await UserManager.GenerateEmailConfirmationTokenAsync(user.Id);
        }

        return IdentityProfileUpdateResult.Success(user, emailChanged, confirmationToken);
    }

    public virtual async Task<string> GenerateTwoFactorCodeAsync(Guid userId)
    {
        var user = await GetUserOrThrowAsync(userId);
        return await UserManager.GenerateTwoFactorTokenAsync(user.Id, "Email");
    }

    public virtual async Task<bool> VerifyTwoFactorCodeAsync(Guid userId, string code)
    {
        var user = await UserManager.FindByIdAsync(userId);
        return user != null && await UserManager.VerifyTwoFactorTokenAsync(user.Id, "Email", code);
    }

    public virtual async Task<IdentityResult> SetTwoFactorEnabledAsync(Guid userId, bool enabled)
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            return IdentityResult.Failed("User not found.");
        }

        if (enabled && string.IsNullOrWhiteSpace(user.Email))
        {
            return IdentityResult.Failed("An email address is required to enable email two-factor authentication.");
        }

        return await UserManager.SetTwoFactorEnabledAsync(user.Id, enabled);
    }

    protected virtual async Task<IdentityUser> GetUserOrThrowAsync(Guid userId)
    {
        var user = await UserManager.FindByIdAsync(userId);
        if (user == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), userId);
        }

        return user;
    }
}

public class IdentityProfileUpdateResult
{
    public IdentityResult Result { get; }

    public IdentityUser? User { get; }

    public bool EmailChanged { get; }

    public string? EmailConfirmationToken { get; }

    public IdentityProfileUpdateResult(
        IdentityResult result,
        IdentityUser? user = null,
        bool emailChanged = false,
        string? emailConfirmationToken = null
    )
    {
        Result = result;
        User = user;
        EmailChanged = emailChanged;
        EmailConfirmationToken = emailConfirmationToken;
    }

    public static IdentityProfileUpdateResult Failed(string error)
    {
        return new IdentityProfileUpdateResult(IdentityResult.Failed(error));
    }

    public static IdentityProfileUpdateResult Failed(IdentityResult result)
    {
        return new IdentityProfileUpdateResult(result);
    }

    public static IdentityProfileUpdateResult Success(
        IdentityUser user,
        bool emailChanged = false,
        string? emailConfirmationToken = null
    )
    {
        return new IdentityProfileUpdateResult(
            IdentityResult.Success,
            user,
            emailChanged,
            emailConfirmationToken
        );
    }
}
