using System.Web.Http.ModelBinding;

namespace Volo.Abp.AspNet.WebApi.Validation;

/// <summary>
/// Validates Web API 2 <see cref="ModelStateDictionary"/> and throws
/// <see cref="Volo.Abp.Validation.AbpValidationException"/> when invalid.
/// </summary>
public interface IAbpApiModelStateValidator
{
    void Validate(ModelStateDictionary modelState);
}
