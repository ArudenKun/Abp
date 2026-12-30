using System;
using System.Globalization;
using System.Linq;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNet.Models;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Http;

namespace Volo.Abp.AspNet.ExceptionHandling;

/// <summary>
/// Default <see cref="ILegacyErrorInfoConverter"/>.
/// Uses the modern <see cref="IExceptionToErrorInfoConverter"/> so error codes, friendly messages,
/// validation errors, localization and sensitive-detail settings stay consistent between the modern
/// <see cref="RemoteServiceErrorResponse"/> and the legacy <see cref="AjaxResponse"/> shapes.
/// </summary>
public class LegacyErrorInfoConverter : ILegacyErrorInfoConverter, ITransientDependency
{
    protected IExceptionToErrorInfoConverter ExceptionToErrorInfoConverter { get; }

    public LegacyErrorInfoConverter(IExceptionToErrorInfoConverter exceptionToErrorInfoConverter)
    {
        ExceptionToErrorInfoConverter = exceptionToErrorInfoConverter;
    }

    public virtual ErrorInfo Convert(Exception exception)
    {
        if (exception == null)
        {
            throw new ArgumentNullException(nameof(exception));
        }

        return Convert(ExceptionToErrorInfoConverter.Convert(exception));
    }

    public virtual ErrorInfo Convert(RemoteServiceErrorInfo errorInfo)
    {
        if (errorInfo == null)
        {
            throw new ArgumentNullException(nameof(errorInfo));
        }

        var code = 0;
        if (!string.IsNullOrWhiteSpace(errorInfo.Code))
        {
            int.TryParse(errorInfo.Code, NumberStyles.Integer, CultureInfo.InvariantCulture, out code);
        }

        return new ErrorInfo(code, errorInfo.Message ?? string.Empty, errorInfo.Details)
        {
            ValidationErrors = errorInfo.ValidationErrors?
                .Select(validationError => new ValidationErrorInfo(
                    validationError.Message ?? string.Empty,
                    validationError.Members))
                .ToArray()
        };
    }
}
