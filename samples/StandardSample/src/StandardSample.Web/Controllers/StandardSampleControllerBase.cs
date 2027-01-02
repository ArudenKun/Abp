using StandardSample.Localization;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace StandardSample.Controllers;

public abstract class StandardSampleControllerBase : AbpController
{
    protected StandardSampleControllerBase()
    {
        LocalizationResource = typeof(StandardSampleResource);
    }
}
