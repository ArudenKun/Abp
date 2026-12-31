using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.SettingManagement;

public static class SettingManagementPermissions
{
    public const string GroupName = "SettingManagement";

    public const string Settings = "AbpSettingManagement.Settings";
}

public class SettingManagementPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            SettingManagementPermissions.GroupName,
            new FixedLocalizableString("Setting management")
        );

        group.AddPermission(
            SettingManagementPermissions.Settings,
            new FixedLocalizableString("Manage settings"),
            MultiTenancySides.Both
        );
    }
}
