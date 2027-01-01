using System.Threading.Tasks;
using System.Web;
using TemplateApp.Localization;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.AspNet.Mvc.UI.Widgets;

namespace TemplateApp.Widgets;

[Widget(
    DisplayName = "Menu:Home",
    DisplayNameResource = typeof(TemplatePrefixResource),
    StyleFiles = new[] { "~/css/template-home-widget.css" },
    ScriptFiles = new[] { "~/abp/widgets/template-home-widget.js" },
    AutoInitialize = true
)]
public class TemplatePrefixHomeWidget : AbpWidget
{
    public override Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context)
    {
        return Task.FromResult(
            RenderPartial(
                context,
                "~/Views/Shared/Components/TemplatePrefixHomeWidget/Default.cshtml",
                context.Model
            )
        );
    }
}
