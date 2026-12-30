using System.ComponentModel.DataAnnotations;
using System.Web.Mvc;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Validation;

/// <summary>
/// Default <see cref="IAbpMvcModelStateValidator"/>.
/// Mirrors modern ABP's <c>ModelStateValidator</c> for the classic MVC model state dictionary.
/// </summary>
public class AbpMvcModelStateValidator : IAbpMvcModelStateValidator, Volo.Abp.DependencyInjection.ITransientDependency
{
    public virtual void Validate(ModelStateDictionary modelState)
    {
        var validationResult = new AbpValidationResult();

        AddErrors(validationResult, modelState);

        if (validationResult.Errors.Count > 0)
        {
            throw new AbpValidationException(
                "ModelState is not valid! See ValidationErrors for details.",
                validationResult.Errors
            );
        }
    }

    public virtual void AddErrors(IAbpValidationResult validationResult, ModelStateDictionary modelState)
    {
        if (modelState.IsValid)
        {
            return;
        }

        foreach (var state in modelState)
        {
            foreach (var error in state.Value.Errors)
            {
                var errorMessage = !string.IsNullOrEmpty(error.ErrorMessage)
                    ? error.ErrorMessage
                    : error.Exception?.Message ?? string.Empty;

                validationResult.Errors.Add(new ValidationResult(errorMessage, new[] { state.Key }));
            }
        }
    }
}
