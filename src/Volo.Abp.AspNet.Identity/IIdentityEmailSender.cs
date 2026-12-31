using System.Threading.Tasks;

namespace Volo.Abp.Identity;

public interface IIdentityEmailSender
{
    Task SendEmailConfirmationLinkAsync(IdentityUser user, string link);

    Task SendPasswordResetLinkAsync(IdentityUser user, string link);

    Task SendTwoFactorCodeAsync(IdentityUser user, string code);
}
