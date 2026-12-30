using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web.Http.ModelBinding;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.WebApi.Validation;

/// <summary>
/// Default <see cref="IAbpApiModelStateValidator"/> implementation.
/// </summary>
public class AbpApiModelStateValidator : IAbpApiModelStateValidator
{
    public virtual void Validate(ModelStateDictionary modelState)
    {
        Check.NotNull(modelState, nameof(modelState));

        if (modelState.IsValid)
        {
            return;
        }

        var validationErrors = new List<ValidationResult>();

        foreach (var state in modelState)
        {
            foreach (var error in state.Value.Errors)
            {
                var message = !string.IsNullOrEmpty(error.ErrorMessage)
                    ? error.ErrorMessage
                    : error.Exception?.Message ?? "Validation error.";

                var memberNames = string.IsNullOrEmpty(state.Key)
                    ? Enumerable.Empty<string>()
                    : new[] { state.Key };

                validationErrors.Add(new ValidationResult(message, memberNames));
            }
        }

        throw new AbpValidationException(
            "ModelState is not valid! See ValidationErrors for details.",
            validationErrors
        );
    }
}
