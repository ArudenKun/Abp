using TemplateApp.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace TemplateApp.Books;

public class TemplatePrefixPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(TemplatePrefixPermissions.GroupName, L("Permission:TemplatePrefix"));

        var booksPermission = myGroup.AddPermission(TemplatePrefixPermissions.Books.Default, L("Permission:Books"));
        booksPermission.AddChild(TemplatePrefixPermissions.Books.Create, L("Permission:Books.Create"));
        booksPermission.AddChild(TemplatePrefixPermissions.Books.Edit, L("Permission:Books.Edit"));
        booksPermission.AddChild(TemplatePrefixPermissions.Books.Delete, L("Permission:Books.Delete"));

        var authorsPermission = myGroup.AddPermission(TemplatePrefixPermissions.Authors.Default, L("Permission:Authors"));
        authorsPermission.AddChild(TemplatePrefixPermissions.Authors.Create, L("Permission:Authors.Create"));
        authorsPermission.AddChild(TemplatePrefixPermissions.Authors.Edit, L("Permission:Authors.Edit"));
        authorsPermission.AddChild(TemplatePrefixPermissions.Authors.Delete, L("Permission:Authors.Delete"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<TemplatePrefixResource>(name);
    }
}
