using Volo.Abp.Modularity;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Validly;

[DependsOn(typeof(AbpValidationModule))]
public class AbpValidlyModule : AbpModule
{
}
