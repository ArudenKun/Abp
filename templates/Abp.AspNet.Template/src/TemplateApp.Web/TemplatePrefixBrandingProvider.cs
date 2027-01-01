using Volo.Abp.Ui.Branding;

namespace TemplateApp;

public class TemplatePrefixBrandingProvider : DefaultBrandingProvider
{
    public override string AppName => TemplatePrefixLocalizer.L("AppName");

    public override string LogoUrl => "~/Content/abp/themes/TemplateUiTheme/logo.svg";

    public override string LogoReverseUrl => LogoUrl;
}
