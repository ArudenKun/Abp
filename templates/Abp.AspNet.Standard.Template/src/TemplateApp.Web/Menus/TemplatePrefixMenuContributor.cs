using System.Threading.Tasks;
using TemplateApp.Localization;
using TemplateApp.MultiTenancy;
using TemplateApp.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.TenantManagement;
using Volo.Abp.UI.Navigation;

namespace TemplateApp.Menus;

public class TemplatePrefixMenuContributor : IMenuContributor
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
        var l = context.GetLocalizer<TemplatePrefixResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                TemplatePrefixMenus.Home,
                l["Menu:Home"].Value,
                "~/",
                icon: TemplatePrefixTheme.Icon("home"),
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "BooksStore",
                l["Menu:TemplatePrefix"].Value,
                icon: TemplatePrefixTheme.Icon("book"),
                order: 10
            )
                .AddItem(
                    new ApplicationMenuItem(
                        "BooksStore.Books",
                        l["Menu:Books"].Value,
                        "~/Books",
                        icon: TemplatePrefixTheme.Icon("book")
                    ).RequirePermissions(TemplatePrefixPermissions.Books.Default)
                )
                .AddItem(
                    new ApplicationMenuItem(
                        "BooksStore.Authors",
                        l["Menu:Authors"].Value,
                        "~/Authors",
                        icon: TemplatePrefixTheme.Icon("userTag")
                    ).RequirePermissions(TemplatePrefixPermissions.Authors.Default)
                )
        );

        var administration = new ApplicationMenuItem(
            "TemplatePrefix.Administration",
            l["Administration"].Value,
            icon: TemplatePrefixTheme.Icon("users"),
            order: 100
        )
            .AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.Users",
                    l["Users"].Value,
                    "~/Users",
                    icon: TemplatePrefixTheme.Icon("users")
                ).RequirePermissions("AbpIdentity.Users")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.Roles",
                    l["Roles"].Value,
                    "~/Roles",
                    icon: TemplatePrefixTheme.Icon("userTag")
                ).RequirePermissions("AbpIdentity.Roles")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.Permissions",
                    l["Permissions"].Value,
                    "~/Permissions",
                    icon: TemplatePrefixTheme.Icon("key")
                ).RequirePermissions("AbpIdentity.Roles.ManagePermissions")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.Settings",
                    l["Menu:Settings"].Value,
                    "~/Settings",
                    icon: TemplatePrefixTheme.Icon("key")
                ).RequirePermissions("AbpSettingManagement.Settings")
            )
            .AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.AuditLogs",
                    l["Menu:AuditLogs"].Value,
                    "~/AuditLogs",
                    icon: TemplatePrefixTheme.Icon("gauge")
                ).RequirePermissions("AbpAuditLogging")
            );

        if (MultiTenancyConsts.IsEnabled)
        {
            administration.AddItem(
                new ApplicationMenuItem(
                    "TemplatePrefix.Administration.Tenants",
                    l["Menu:Tenants"].Value,
                    "~/Tenants",
                    icon: TemplatePrefixTheme.Icon("users")
                ).RequirePermissions(TenantManagementPermissions.Tenants.Default)
            );
        }

        context.Menu.AddItem(administration);

        return Task.CompletedTask;
    }

    protected virtual Task ConfigureUserMenuAsync(MenuConfigurationContext context)
    {
        var l = context.GetLocalizer<TemplatePrefixResource>();

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "TemplatePrefix.User.Profile",
                l["Menu:Profile"].Value,
                "~/Account/ManageProfile",
                icon: TemplatePrefixTheme.Icon("user"),
                order: 1
            )
        );

        context.Menu.AddItem(
            new ApplicationMenuItem(
                "TemplatePrefix.User.Logout",
                l["Logout"].Value,
                "~/Account/Logout",
                icon: TemplatePrefixTheme.Icon("signOut"),
                order: 2
            )
        );

        return Task.CompletedTask;
    }
}
