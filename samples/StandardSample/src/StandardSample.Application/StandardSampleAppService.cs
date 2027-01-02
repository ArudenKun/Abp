using StandardSample.Localization;
using Volo.Abp.Application.Services;

namespace StandardSample;

public abstract class StandardSampleAppService : ApplicationService
{
    protected StandardSampleAppService()
    {
        LocalizationResource = typeof(StandardSampleResource);
    }
}
