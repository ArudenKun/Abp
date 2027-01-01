using System;

namespace Volo.Abp.Http.FluentValidation;

/// <summary>
/// Modern ABP namespace alias for the FluentValidation API description contributor.
/// </summary>
public class FluentValidationPropertyApiDescriptionModelContributor :
    Volo.Abp.AspNet.FluentValidation.FluentValidationPropertyApiDescriptionModelContributor
{
    public FluentValidationPropertyApiDescriptionModelContributor(IServiceProvider serviceProvider)
        : base(serviceProvider)
    {
    }
}
