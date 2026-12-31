using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;

namespace Volo.Abp.Identity.Owin;

public class IdentitySignInManager : SignInManager<IdentityUser, Guid>
{
    private readonly IAuthenticationManager _authenticationManager;

    public IdentitySignInManager(
        IdentityUserManager userManager,
        IAuthenticationManager authenticationManager
    )
        : base(userManager, authenticationManager)
    {
        _authenticationManager = Check.NotNull(authenticationManager, nameof(authenticationManager));
    }

    public virtual void SignOut()
    {
        _authenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
    }

    public virtual async Task SignInWithClaimsAsync(
        IdentityUser user,
        bool isPersistent,
        ClaimsIdentity identity
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(identity, nameof(identity));

        _authenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
        _authenticationManager.SignIn(
            new AuthenticationProperties { IsPersistent = isPersistent },
            identity
        );

        await Task.CompletedTask;
    }
}
