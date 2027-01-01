using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Books;
using Abp.AspNet.SampleApp.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.UI.Navigation;

namespace Abp.AspNet.SampleApp.Menus;

public class SampleAppMenuContributor : IMenuContributor
{
    public virtual async Task ConfigureMenuAsync(MenuConfigurationContext context)
    {
        if (context.Menu.Name == StandardMenus.Main)
        {
            await ConfigureMainMenuAsync(context);
        }
        else if (context.Menu.Name == StandardMenus.User)
        {
            await ConfigureUserMenuAsync(context);
        }
    }

    protected virtual Task ConfigureMainMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<SampleAppResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Home",
                l["Menu:Home"].Value,
                "~/",
                icon: SampleAppUi.Icon("home"),
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.BookStore",
                l["Menu:SampleApp"].Value,
                icon: SampleAppUi.Icon("book"),
                order: 10
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Books",
                        l["Menu:Books"].Value,
                        "~/Books",
                        icon: SampleAppUi.Icon("book")
                    ).RequirePermissions(SampleAppPermissions.Books.Default)
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Authors",
                        l["Menu:Authors"].Value,
                        "~/Authors",
                        icon: SampleAppUi.Icon("userTag")
                    ).RequirePermissions(SampleAppPermissions.Authors.Default)
                )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Blob",
                l["Blob"].Value,
                "~/Blob",
                icon: SampleAppUi.Icon("cloud"),
                order: 20
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.VirtualFiles",
                l["VirtualFiles"].Value,
                "~/VirtualFiles",
                icon: SampleAppUi.Icon("folder"),
                order: 21
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.RealTime",
                l["RealTime"].Value,
                "~/RealTime",
                icon: SampleAppUi.Icon("broadcast"),
                order: 22
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Jobs",
                l["Jobs"].Value,
                "~/Jobs",
                icon: SampleAppUi.Icon("bolt"),
                order: 23
            ).RequirePermissions("AbpIdentity.Users")
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Administration",
                l["Administration"].Value,
                icon: SampleAppUi.Icon("users"),
                order: 100
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Users",
                        l["Users"].Value,
                        "~/Users",
                        icon: SampleAppUi.Icon("users")
                    ).RequirePermissions("AbpIdentity.Users")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Roles",
                        l["Roles"].Value,
                        "~/Roles",
                        icon: SampleAppUi.Icon("userTag")
                    ).RequirePermissions("AbpIdentity.Roles")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Permissions",
                        l["Permissions"].Value,
                        "~/Permissions",
                        icon: SampleAppUi.Icon("key")
                    ).RequirePermissions("AbpIdentity.Roles.ManagePermissions")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Settings",
                        l["Menu:Settings"].Value,
                        "~/Settings",
                        icon: SampleAppUi.Icon("key")
                    ).RequirePermissions("AbpSettingManagement.Settings")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.AuditLogs",
                        l["Menu:AuditLogs"].Value,
                        "~/AuditLogs",
                        icon: SampleAppUi.Icon("gauge")
                    ).RequirePermissions("AbpAuditLogging")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Hangfire",
                        "Hangfire Dashboard",
                        "~/hangfire",
                        icon: SampleAppUi.Icon("gauge"),
                        target: "_blank"
                    ).RequirePermissions("AbpIdentity.Users")
                )
        );

        return Task.CompletedTask;
    }

    protected virtual Task ConfigureUserMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<SampleAppResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.User.Profile",
                l["Menu:Profile"].Value,
                "~/Account/ManageProfile",
                icon: SampleAppUi.Icon("user"),
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.User.Logout",
                l["Logout"].Value,
                "~/Account/Logout",
                icon: SampleAppUi.Icon("signOut"),
                order: 2
            )
        );

        return Task.CompletedTask;
    }
}
