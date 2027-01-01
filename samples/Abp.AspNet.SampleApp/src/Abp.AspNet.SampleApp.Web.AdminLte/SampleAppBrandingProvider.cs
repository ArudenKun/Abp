using Abp.AspNet.SampleApp.Localization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Ui.Branding;

namespace Abp.AspNet.SampleApp;

public class SampleAppBrandingProvider : DefaultBrandingProvider
{
    private readonly IStringLocalizer _localizer;

    public SampleAppBrandingProvider(IStringLocalizerFactory stringLocalizerFactory)
    {
        _localizer = stringLocalizerFactory.Create(typeof(SampleAppResource));
    }

    public override string AppName => _localizer["AppName"].Value;

    public override string LogoUrl => "~/abp/themes/adminlte/logo.svg";

    public override string LogoReverseUrl => LogoUrl;
}
