using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Abp.AspNet.SampleApp.Books;

public class SampleAppPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var bookGroup = context.AddGroup(
            SampleAppPermissions.BooksGroup,
            new FixedLocalizableString("Books")
        );

        var books = bookGroup.AddPermission(
            SampleAppPermissions.Books.Default,
            new FixedLocalizableString("Books"),
            MultiTenancySides.Both
        );

        books.AddChild(
            SampleAppPermissions.Books.Create,
            new FixedLocalizableString("Create"),
            MultiTenancySides.Both
        );
        books.AddChild(
            SampleAppPermissions.Books.Update,
            new FixedLocalizableString("Update"),
            MultiTenancySides.Both
        );
        books.AddChild(
            SampleAppPermissions.Books.Delete,
            new FixedLocalizableString("Delete"),
            MultiTenancySides.Both
        );

        var authorGroup = context.AddGroup(
            SampleAppPermissions.AuthorsGroup,
            new FixedLocalizableString("Authors")
        );

        var authors = authorGroup.AddPermission(
            SampleAppPermissions.Authors.Default,
            new FixedLocalizableString("Authors"),
            MultiTenancySides.Both
        );

        authors.AddChild(
            SampleAppPermissions.Authors.Create,
            new FixedLocalizableString("Create"),
            MultiTenancySides.Both
        );
        authors.AddChild(
            SampleAppPermissions.Authors.Update,
            new FixedLocalizableString("Update"),
            MultiTenancySides.Both
        );
        authors.AddChild(
            SampleAppPermissions.Authors.Delete,
            new FixedLocalizableString("Delete"),
            MultiTenancySides.Both
        );
    }
}
