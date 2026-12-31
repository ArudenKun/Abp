using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Volo.Abp.AuditLogging;

public static class AuditLoggingPermissions
{
    public const string GroupName = "AuditLogging";

    public const string AuditLogs = "AbpAuditLogging";
}

public class AuditLoggingPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            AuditLoggingPermissions.GroupName,
            new FixedLocalizableString("Audit logging")
        );

        group.AddPermission(
            AuditLoggingPermissions.AuditLogs,
            new FixedLocalizableString("Audit logs"),
            MultiTenancySides.Both
        );
    }
}
