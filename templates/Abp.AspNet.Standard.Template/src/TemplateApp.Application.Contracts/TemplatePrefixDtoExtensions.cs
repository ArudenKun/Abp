using Volo.Abp.ObjectExtending;
using Volo.Abp.Threading;

namespace TemplateApp;

public static class TemplatePrefixDtoExtensions
{
    private static readonly OneTimeRunner OneTimeRunner = new();

    public static void Configure()
    {
        OneTimeRunner.Run(() =>
        {
            // ObjectExtensionManager.Instance.AddOrUpdateProperty<IdentityRoleDto, string>("Title");
        });
    }
}
