namespace Volo.Abp.AspNet.Models;

/// <summary>
/// Legacy ABP AJAX response envelope. Opt in with <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/>.
/// </summary>
public abstract class AjaxResponseBase
{
    /// <summary>
    /// Can be used to redirect the user to a specified URL.
    /// </summary>
    public string? TargetUrl { get; set; }

    /// <summary>
    /// Indicates whether the request succeeded. <see cref="Error"/> is set when false.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error details (only set when <see cref="Success"/> is false).
    /// </summary>
    public ErrorInfo? Error { get; set; }

    /// <summary>
    /// Indicates that the current user has no privilege to perform this request.
    /// </summary>
    public bool UnAuthorizedRequest { get; set; }

    /// <summary>
    /// Signature used by clients to detect a response wrapped by ABP.
    /// </summary>
    public bool __abp => true;
}
