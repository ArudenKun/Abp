using TemplateApp.Localization;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace TemplateApp.Controllers;

public abstract class TemplatePrefixControllerBase : AbpController
{
    protected TemplatePrefixControllerBase()
    {
        LocalizationResource = typeof(TemplatePrefixResource);
    }
}
