using System;

namespace Volo.Abp.AspNet.Models;

/// <summary>
/// Legacy ABP error shape used when <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/> is enabled.
/// Property defaults mirror the legacy DTO: <see cref="Details"/> and <see cref="ValidationErrors"/>
/// stay <c>null</c> unless they have a value, which legacy JavaScript clients rely on.
/// </summary>
[Serializable]
public class ErrorInfo
{
    public int Code { get; set; }

    public string? Message { get; set; }

    public string? Details { get; set; }

    public ValidationErrorInfo[]? ValidationErrors { get; set; }

    public ErrorInfo()
    {
    }

    public ErrorInfo(string? message)
    {
        Message = message;
    }

    public ErrorInfo(int code)
    {
        Code = code;
    }

    public ErrorInfo(int code, string? message)
        : this(message)
    {
        Code = code;
    }

    public ErrorInfo(string? message, string? details)
        : this(message)
    {
        Details = details;
    }

    public ErrorInfo(int code, string? message, string? details)
        : this(message, details)
    {
        Code = code;
    }
}
