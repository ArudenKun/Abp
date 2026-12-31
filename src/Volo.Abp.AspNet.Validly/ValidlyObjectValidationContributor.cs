using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Validly;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Validly;

/// <summary>
/// Runs Validly source-generated validation on objects implementing <see cref="IValidatable"/>
/// and contributes the resulting messages to ABP validation.
/// </summary>
public class ValidlyObjectValidationContributor : IObjectValidationContributor, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public ValidlyObjectValidationContributor(IServiceProvider serviceProvider)
    {
        _serviceProvider = Check.NotNull(serviceProvider, nameof(serviceProvider));
    }

    public virtual async Task AddErrorsAsync(ObjectValidationContext context)
    {
        Check.NotNull(context, nameof(context));

        if (context.ValidatingObject is not IValidatable validatable)
        {
            return;
        }

        using var result = await validatable
            .ValidateAsync(_serviceProvider, CancellationToken.None)
            .ConfigureAwait(false);

        if (result.IsSuccess)
        {
            return;
        }

        foreach (var globalMessage in result.Global)
        {
            context.Errors.Add(
                new System.ComponentModel.DataAnnotations.ValidationResult(
                    FormatMessage(globalMessage)
                )
            );
        }

        foreach (var propertyResult in result.Properties)
        {
            var memberName = propertyResult.PropertyPath.Replace('/', '.');

            foreach (var message in propertyResult.Messages)
            {
                context.Errors.Add(
                    new System.ComponentModel.DataAnnotations.ValidationResult(
                        FormatMessage(message),
                        new[] { memberName }
                    )
                );
            }
        }
    }

    protected virtual string FormatMessage(ValidationMessage message)
    {
        if (message.Args == null || message.Args.Length == 0)
        {
            return message.Message;
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, message.Message, message.Args);
        }
        catch (FormatException)
        {
            return message.Message;
        }
    }
}
