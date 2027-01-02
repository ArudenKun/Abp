using Volo.Abp.ObjectExtending;
using Volo.Abp.Threading;

namespace StandardSample;

public static class StandardSampleDtoExtensions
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
