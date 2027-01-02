using Microsoft.Extensions.Localization;
using TemplateApp.Localization;
using Volo.Abp.Ui.Branding;

namespace TemplateApp;

public class TemplatePrefixBrandingProvider : DefaultBrandingProvider
{
    private readonly IStringLocalizer _localizer;

    public TemplatePrefixBrandingProvider(IStringLocalizerFactory stringLocalizerFactory)
    {
        _localizer = stringLocalizerFactory.Create(typeof(TemplatePrefixResource));
    }

    public override string AppName => _localizer["AppName"].Value;

    public override string LogoUrl => "~/abp/themes/TemplateUiTheme/logo.svg";

    public override string LogoReverseUrl => LogoUrl;
}
