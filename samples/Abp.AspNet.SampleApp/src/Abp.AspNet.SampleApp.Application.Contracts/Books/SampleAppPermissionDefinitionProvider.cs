using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace Abp.AspNet.SampleApp.Books;

public class SampleAppPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(
            SampleAppPermissions.BooksGroup,
            new FixedLocalizableString("Books")
        );

        var books = group.AddPermission(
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
    }
}
