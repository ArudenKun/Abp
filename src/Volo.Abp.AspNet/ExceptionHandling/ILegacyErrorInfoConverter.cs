using System;
using Volo.Abp.AspNet.Models;
using Volo.Abp.Http;

namespace Volo.Abp.AspNet.ExceptionHandling;

/// <summary>
/// Converts exceptions and modern <see cref="RemoteServiceErrorInfo"/> objects to the legacy
/// <see cref="ErrorInfo"/> shape used by <see cref="AjaxResponse"/>.
/// </summary>
public interface ILegacyErrorInfoConverter
{
    /// <summary>
    /// Converts an exception using the modern ABP exception-to-error-info pipeline and maps the
    /// result to the legacy <see cref="ErrorInfo"/> shape.
    /// </summary>
    ErrorInfo Convert(Exception exception);

    /// <summary>
    /// Maps a modern <see cref="RemoteServiceErrorInfo"/> to the legacy <see cref="ErrorInfo"/> shape.
    /// </summary>
    ErrorInfo Convert(RemoteServiceErrorInfo errorInfo);
}
