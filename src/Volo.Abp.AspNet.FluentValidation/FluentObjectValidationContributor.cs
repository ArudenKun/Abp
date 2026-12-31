using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.FluentValidation;

public class FluentObjectValidationContributor : IObjectValidationContributor, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public FluentObjectValidationContributor(IServiceProvider serviceProvider)
    {
        _serviceProvider = Check.NotNull(serviceProvider, nameof(serviceProvider));
    }

    public virtual async Task AddErrorsAsync(ObjectValidationContext context)
    {
        Check.NotNull(context, nameof(context));

        var validatingObject = context.ValidatingObject;
        var validatingObjectType = validatingObject.GetType();
        var validatorServiceType = typeof(IValidator<>).MakeGenericType(validatingObjectType);

        if (_serviceProvider.GetService(validatorServiceType) is not IValidator validator)
        {
            return;
        }

        var validationContextType = typeof(ValidationContext<>).MakeGenericType(validatingObjectType);
        var validationContext = (IValidationContext)Activator.CreateInstance(
            validationContextType,
            validatingObject
        )!;

        var validationResult = await validator
            .ValidateAsync(validationContext, CancellationToken.None)
            .ConfigureAwait(false);

        if (!validationResult.IsValid)
        {
            context.Errors.AddRange(
                validationResult.Errors.Select(error => new System.ComponentModel.DataAnnotations.ValidationResult(
                    error.ErrorMessage,
                    new[] { error.PropertyName }
                ))
            );
        }
    }
}
