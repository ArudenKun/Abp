using System;

namespace Volo.Abp.AspNet.Models;

/// <summary>
/// Legacy ABP validation error shape used with <see cref="ErrorInfo"/> and <see cref="AjaxResponse"/>.
/// Property defaults mirror the legacy DTO (members are omitted / null unless known).
/// </summary>
[Serializable]
public class ValidationErrorInfo
{
    public string? Message { get; set; }

    public string[]? Members { get; set; }

    public ValidationErrorInfo()
    {
    }

    public ValidationErrorInfo(string? message)
    {
        Message = message;
    }

    public ValidationErrorInfo(string? message, string[]? members)
        : this(message)
    {
        Members = members;
    }

    public ValidationErrorInfo(string? message, string? member)
        : this(message, member == null ? null : new[] { member })
    {
    }
}
