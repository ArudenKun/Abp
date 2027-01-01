using Volo.Abp.Ui.Branding;

namespace Abp.AspNet.SampleApp;

public class SampleAppBrandingProvider : DefaultBrandingProvider
{
    public override string AppName => SampleAppLocalizer.L("AppName");

    public override string LogoUrl => "~/Content/abp/themes/adminlte/logo.svg";

    public override string LogoReverseUrl => LogoUrl;
}
