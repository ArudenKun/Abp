using System.Threading.Tasks;
using Volo.Abp.AspNet.Mvc.UI.Toolbars;

namespace Abp.AspNet.SampleApp.Menus;

public class SampleAppToolbarContributor : IToolbarContributor
{
    public virtual Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name == StandardToolbars.Main)
        {
            context.Toolbar.Items.Add(
                new ToolbarItem("~/Views/Themes/AdminLte/Partials/UserMenu.cshtml")
                {
                    Name = "UserMenu",
                    Order = 100
                }
            );
        }

        return Task.CompletedTask;
    }
}
