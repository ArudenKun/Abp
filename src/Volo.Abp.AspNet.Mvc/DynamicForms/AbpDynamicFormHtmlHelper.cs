using System.Web;
using System.Web.Mvc;

namespace Volo.Abp.AspNet.Mvc.DynamicForms;

public static class AbpDynamicFormHtmlHelper
{
    public static IHtmlString AbpDynamicForm(
        this HtmlHelper htmlHelper,
        object? model,
        AbpDynamicFormOptions? options = null)
    {
        return AbpDynamicFormRenderer.RenderForm(htmlHelper, model, options ?? new AbpDynamicFormOptions());
    }

    public static IHtmlString AbpDynamicFormFields(
        this HtmlHelper htmlHelper,
        object? model,
        AbpDynamicFormOptions? options = null)
    {
        return AbpDynamicFormRenderer.RenderFields(htmlHelper, model, options ?? new AbpDynamicFormOptions());
    }

    /// <summary>
    /// MVC 5 equivalent of the modern &lt;abp-form-content /&gt; tag helper.
    /// Renders the model/extension fields at a chosen location inside a form.
    /// </summary>
    public static IHtmlString AbpFormContent(
        this HtmlHelper htmlHelper,
        object? model,
        AbpDynamicFormOptions? options = null)
    {
        return AbpDynamicFormRenderer.RenderFields(htmlHelper, model, options ?? new AbpDynamicFormOptions());
    }
}
