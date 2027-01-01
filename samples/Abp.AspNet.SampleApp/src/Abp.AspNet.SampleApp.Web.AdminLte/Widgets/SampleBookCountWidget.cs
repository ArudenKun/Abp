using System.Threading.Tasks;
using System.Web;
using Volo.Abp.AspNet.Mvc.UI;
using Volo.Abp.AspNet.Mvc.UI.Widgets;

namespace Abp.AspNet.SampleApp.Widgets;

[Widget(
    DisplayName = "Book count",
    StyleFiles = new[] { "~/Content/css/sample-book-count-widget.css" },
    ScriptFiles = new[] { "~/Content/abp/widgets/sample-book-count-widget.js" },
    AutoInitialize = true
)]
public class SampleBookCountWidget : AbpWidget
{
    public override Task<IHtmlString> RenderAsync(AbpViewItemRenderContext context)
    {
        return Task.FromResult(
            RenderPartial(
                context,
                "~/Views/Shared/Components/SampleBookCount/Default.cshtml",
                context.Model
            )
        );
    }
}
