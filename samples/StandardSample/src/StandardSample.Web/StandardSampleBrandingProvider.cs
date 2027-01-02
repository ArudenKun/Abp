using Microsoft.Extensions.Localization;
using StandardSample.Localization;
using Volo.Abp.Ui.Branding;

namespace StandardSample;

public class StandardSampleBrandingProvider : DefaultBrandingProvider
{
    private readonly IStringLocalizer _localizer;

    public StandardSampleBrandingProvider(IStringLocalizerFactory stringLocalizerFactory)
    {
        _localizer = stringLocalizerFactory.Create(typeof(StandardSampleResource));
    }

    public override string AppName => _localizer["AppName"].Value;

    public override string LogoUrl => "~/abp/themes/basic/logo.svg";

    public override string LogoReverseUrl => LogoUrl;
}
