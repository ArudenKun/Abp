using Volo.Abp.Application.Services;

namespace Volo.Abp.Identity;

public abstract class IdentityAppServiceBase : ApplicationService
{
    protected IdentityAppServiceBase()
    {
        LocalizationResource = typeof(Localization.IdentityResource);
    }
}
