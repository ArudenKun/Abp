using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace TemplateApp.Books;

public class TemplatePrefixPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            TemplatePrefixPermissions.BooksGroup,
            new FixedLocalizableString("Books")
        );

        var books = group.AddPermission(
            TemplatePrefixPermissions.Books.Default,
            new FixedLocalizableString("Books"),
            MultiTenancySides.Both
        );

        books.AddChild(
            TemplatePrefixPermissions.Books.Create,
            new FixedLocalizableString("Create"),
            MultiTenancySides.Both
        );
        books.AddChild(
            TemplatePrefixPermissions.Books.Update,
            new FixedLocalizableString("Update"),
            MultiTenancySides.Both
        );
        books.AddChild(
            TemplatePrefixPermissions.Books.Delete,
            new FixedLocalizableString("Delete"),
            MultiTenancySides.Both
        );
    }
}
