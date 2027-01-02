using System.Threading.Tasks;
using StandardSample.Localization;
using StandardSample.MultiTenancy;
using StandardSample.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.TenantManagement;
using Volo.Abp.UI.Navigation;

namespace StandardSample.Menus;

public class StandardSampleMenuContributor : IMenuContributor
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
        var l = context.GetLocalizer<StandardSampleResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                StandardSampleMenus.Home,
                l["Menu:Home"].Value,
                "~/",
                icon: "fa fa-home",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "BooksStore",
                l["Menu:StandardSample"].Value,
                icon: "fa fa-book",
                order: 10
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "BooksStore.Books",
                        l["Menu:Books"].Value,
                        "~/Books",
                        icon: "fa fa-book"
                    ).RequirePermissions(StandardSamplePermissions.Books.Default)
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "BooksStore.Authors",
                        l["Menu:Authors"].Value,
                        "~/Authors",
                        icon: "fa fa-user-tag"
                    ).RequirePermissions(StandardSamplePermissions.Authors.Default)
                )
        );

        var administration = new ApplicationMenuItem(
            "StandardSample.Administration",
            l["Administration"].Value,
            icon: "fa fa-users",
            order: 100
        )
            .AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.Users",
                    l["Users"].Value,
                    "~/Users",
                    icon: "fa fa-users"
                ).RequirePermissions("AbpIdentity.Users")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.Roles",
                    l["Roles"].Value,
                    "~/Roles",
                    icon: "fa fa-user-tag"
                ).RequirePermissions("AbpIdentity.Roles")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.Permissions",
                    l["Permissions"].Value,
                    "~/Permissions",
                    icon: "fa fa-key"
                ).RequirePermissions("AbpIdentity.Roles.ManagePermissions")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.Settings",
                    l["Menu:Settings"].Value,
                    "~/Settings",
                    icon: "fa fa-key"
                ).RequirePermissions("AbpSettingManagement.Settings")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.AuditLogs",
                    l["Menu:AuditLogs"].Value,
                    "~/AuditLogs",
                    icon: "fa fa-gauge"
                ).RequirePermissions("AbpAuditLogging")
            );

        if (MultiTenancyConsts.IsEnabled)
        {
            administration.AddItem(
                new ApplicationMenuItem(
                    "StandardSample.Administration.Tenants",
                    l["Menu:Tenants"].Value,
                    "~/Tenants",
                    icon: "fa fa-building"
                ).RequirePermissions(TenantManagementPermissions.Tenants.Default)
            );
        }

        context.Menu.AddItem(administration);

        return Task.CompletedTask;
    }

    protected virtual Task ConfigureUserMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<StandardSampleResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "StandardSample.User.Profile",
                l["Menu:Profile"].Value,
                "~/Account/ManageProfile",
                icon: "fa fa-user-circle",
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "StandardSample.User.Logout",
                l["Logout"].Value,
                "~/Account/Logout",
                icon: "fa fa-sign-out-alt",
                order: 2
            )
        );

        return Task.CompletedTask;
    }
}
