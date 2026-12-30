using System.Web.Mvc;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Validation;

/// <summary>
/// Validates MVC <see cref="ModelStateDictionary"/> instances using ABP validation errors.
/// </summary>
public interface IAbpMvcModelStateValidator
{
    void Validate(ModelStateDictionary modelState);

    void AddErrors(IAbpValidationResult validationResult, ModelStateDictionary modelState);
}
