using StandardSample.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace StandardSample.Permissions;

public class StandardSamplePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(StandardSamplePermissions.GroupName, L("Permission:StandardSample"));

        var booksPermission = myGroup.AddPermission(StandardSamplePermissions.Books.Default, L("Permission:Books"));
        booksPermission.AddChild(StandardSamplePermissions.Books.Create, L("Permission:Books.Create"));
        booksPermission.AddChild(StandardSamplePermissions.Books.Edit, L("Permission:Books.Edit"));
        booksPermission.AddChild(StandardSamplePermissions.Books.Delete, L("Permission:Books.Delete"));

        var authorsPermission = myGroup.AddPermission(StandardSamplePermissions.Authors.Default, L("Permission:Authors"));
        authorsPermission.AddChild(StandardSamplePermissions.Authors.Create, L("Permission:Authors.Create"));
        authorsPermission.AddChild(StandardSamplePermissions.Authors.Edit, L("Permission:Authors.Edit"));
        authorsPermission.AddChild(StandardSamplePermissions.Authors.Delete, L("Permission:Authors.Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<StandardSampleResource>(name);
    }
}
