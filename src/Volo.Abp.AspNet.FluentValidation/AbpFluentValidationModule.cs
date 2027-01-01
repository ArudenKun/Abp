using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Http.Modeling;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.FluentValidation;

[DependsOn(typeof(AbpValidationModule))]
public class AbpFluentValidationModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddConventionalRegistrar(new AbpFluentValidationConventionalRegistrar());
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddEnumerable(
            ServiceDescriptor.Transient<
                IPropertyApiDescriptionModelContributor,
                Volo.Abp.Http.FluentValidation.FluentValidationPropertyApiDescriptionModelContributor
            >()
        );
    }
}
