using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace TemplateApp.Books;

public class TemplatePrefixPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var bookGroup = context.AddGroup(
            TemplatePrefixPermissions.BooksGroup,
            new FixedLocalizableString("Books")
        );

        var books = bookGroup.AddPermission(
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

        var authorGroup = context.AddGroup(
            TemplatePrefixPermissions.AuthorsGroup,
            new FixedLocalizableString("Authors")
        );

        var authors = authorGroup.AddPermission(
            TemplatePrefixPermissions.Authors.Default,
            new FixedLocalizableString("Authors"),
            MultiTenancySides.Both
        );

        authors.AddChild(
            TemplatePrefixPermissions.Authors.Create,
            new FixedLocalizableString("Create"),
            MultiTenancySides.Both
        );
        authors.AddChild(
            TemplatePrefixPermissions.Authors.Update,
            new FixedLocalizableString("Update"),
            MultiTenancySides.Both
        );
        authors.AddChild(
            TemplatePrefixPermissions.Authors.Delete,
            new FixedLocalizableString("Delete"),
            MultiTenancySides.Both
        );
    }
}
