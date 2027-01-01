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
                icon: "bi bi-house-door-fill",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.BookStore",
                l["Menu:SampleApp"].Value,
                icon: "bi bi-book",
                order: 10
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Books",
                        l["Menu:Books"].Value,
                        "~/Books",
                        icon: "bi bi-book"
                    ).RequirePermissions(SampleAppPermissions.Books.Default)
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Authors",
                        l["Menu:Authors"].Value,
                        "~/Authors",
                        icon: "bi bi-person-badge"
                    ).RequirePermissions(SampleAppPermissions.Authors.Default)
                )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Blob",
                l["Blob"].Value,
                "~/Blob",
                icon: "bi bi-cloud-arrow-up",
                order: 20
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.VirtualFiles",
                l["VirtualFiles"].Value,
                "~/VirtualFiles",
                icon: "bi bi-folder2-open",
                order: 21
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.RealTime",
                l["RealTime"].Value,
                "~/RealTime",
                icon: "bi bi-broadcast",
                order: 22
            ).RequirePermissions(SampleAppPermissions.Books.Default)
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Jobs",
                l["Jobs"].Value,
                "~/Jobs",
                icon: "bi bi-lightning-charge-fill",
                order: 23
            ).RequirePermissions("AbpIdentity.Users")
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.Administration",
                l["Administration"].Value,
                icon: "bi bi-people-fill",
                order: 100
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Users",
                        l["Users"].Value,
                        "~/Users",
                        icon: "bi bi-people-fill"
                    ).RequirePermissions("AbpIdentity.Users")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Roles",
                        l["Roles"].Value,
                        "~/Roles",
                        icon: "bi bi-person-badge"
                    ).RequirePermissions("AbpIdentity.Roles")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Permissions",
                        l["Permissions"].Value,
                        "~/Permissions",
                        icon: "bi bi-key-fill"
                    ).RequirePermissions("AbpIdentity.Roles.ManagePermissions")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Settings",
                        l["Menu:Settings"].Value,
                        "~/Settings",
                        icon: "bi bi-key-fill"
                    ).RequirePermissions("AbpSettingManagement.Settings")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.AuditLogs",
                        l["Menu:AuditLogs"].Value,
                        "~/AuditLogs",
                        icon: "bi bi-speedometer2"
                    ).RequirePermissions("AbpAuditLogging")
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "SampleApp.Administration.Hangfire",
                        "Hangfire Dashboard",
                        "~/hangfire",
                        icon: "bi bi-speedometer2",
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
                icon: "bi bi-person-circle",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "SampleApp.User.Logout",
                l["Logout"].Value,
                "~/Account/Logout",
                icon: "bi bi-box-arrow-right",
                order: 2
            )
        );

        return Task.CompletedTask;
    }
}
