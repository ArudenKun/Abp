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
                icon: "fa fa-home",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.BookStore",
                l["Menu:SampleApp"].Value,
                icon: "fa fa-book",
                order: 10
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Books",
                        l["Menu:Books"].Value,
                        "~/Books",
                        icon: "fa fa-book"
                    ).RequirePermissions(SampleAppPermissions.Books.Default)
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Authors",
                        l["Menu:Authors"].Value,
                        "~/Authors",
                        icon: "fa fa-user-tag"
                    ).RequirePermissions(SampleAppPermissions.Authors.Default)
                )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Blob",
                l["Blob"].Value,
                "~/Blob",
                icon: "fa fa-cloud-arrow-up",
                order: 20
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.VirtualFiles",
                l["VirtualFiles"].Value,
                "~/VirtualFiles",
                icon: "fa fa-folder-open",
                order: 21
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.RealTime",
                l["RealTime"].Value,
                "~/RealTime",
                icon: "fa fa-broadcast-tower",
                order: 22
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Jobs",
                l["Jobs"].Value,
                "~/Jobs",
                icon: "fa fa-bolt",
                order: 23
            ).RequirePermissions("AbpIdentity.Users")
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Administration",
                l["Administration"].Value,
                icon: "fa fa-users",
                order: 100
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Users",
                        l["Users"].Value,
                        "~/Users",
                        icon: "fa fa-users"
                    ).RequirePermissions("AbpIdentity.Users")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Roles",
                        l["Roles"].Value,
                        "~/Roles",
                        icon: "fa fa-user-tag"
                    ).RequirePermissions("AbpIdentity.Roles")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Permissions",
                        l["Permissions"].Value,
                        "~/Permissions",
                        icon: "fa fa-key"
                    ).RequirePermissions("AbpIdentity.Roles.ManagePermissions")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Settings",
                        l["Menu:Settings"].Value,
                        "~/Settings",
                        icon: "fa fa-key"
                    ).RequirePermissions("AbpSettingManagement.Settings")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.AuditLogs",
                        l["Menu:AuditLogs"].Value,
                        "~/AuditLogs",
                        icon: "fa fa-gauge"
                    ).RequirePermissions("AbpAuditLogging")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Hangfire",
                        "Hangfire Dashboard",
                        "~/hangfire",
                        icon: "fa fa-gauge",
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
                icon: "fa fa-user-circle",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.User.Logout",
                l["Logout"].Value,
                "~/Account/Logout",
                icon: "fa fa-sign-out-alt",
                order: 2
            )
        );

        return Task.CompletedTask;
    }
}
