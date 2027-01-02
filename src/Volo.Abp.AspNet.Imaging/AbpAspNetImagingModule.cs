using Volo.Abp.Imaging;
using Volo.Abp.Modularity;

namespace Volo.Abp.AspNet.Imaging;

/// <summary>
/// Optional module that adds MVC 5 and Web API 2 action filter attributes for ABP imaging services.
/// </summary>
[DependsOn(typeof(AbpImagingAbstractionsModule))]
public class AbpAspNetImagingModule : AbpModule
{
}
