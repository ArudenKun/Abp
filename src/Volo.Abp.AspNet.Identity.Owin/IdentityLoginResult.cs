using System.Security.Claims;

namespace Volo.Abp.Identity.Owin;

public enum IdentityLoginResultType
{
    InvalidUserNameOrEmailAddress,
    InvalidPassword,
    LockedOut,
    UserIsNotActive,
    UserEmailIsNotConfirmed,
    Success
}

public class IdentityLoginResult
{
    public IdentityLoginResultType Result { get; }

    public IdentityUser? User { get; }

    public ClaimsIdentity? Identity { get; }

    public IdentityLoginResult(
        IdentityLoginResultType result,
        IdentityUser? user = null,
        ClaimsIdentity? identity = null
    )
    {
        Result = result;
        User = user;
        Identity = identity;
    }
}
