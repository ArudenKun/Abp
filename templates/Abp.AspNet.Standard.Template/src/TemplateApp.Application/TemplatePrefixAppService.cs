using TemplateApp.Localization;
using Volo.Abp.Application.Services;

namespace TemplateApp;

public abstract class TemplatePrefixAppService : ApplicationService
{
    protected TemplatePrefixAppService()
    {
        LocalizationResource = typeof(TemplatePrefixResource);
    }
}
