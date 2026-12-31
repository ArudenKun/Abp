using System.Linq;
using Microsoft.AspNet.Identity;

namespace Volo.Abp.Identity;

internal static class IdentityResultHelper
{
    public static void CheckErrors(this IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = result.Errors != null && result.Errors.Any()
                ? string.Join(" ", result.Errors)
                : "Identity operation failed.";
            throw new UserFriendlyException(errors);
        }
    }
}
