using Volo.Abp.Http;

namespace Volo.Abp.AspNet.Mvc.ExceptionHandling;

/// <summary>
/// Safe view model passed to HTML error pages. Full exception details remain in logs.
/// </summary>
public class AbpMvcErrorViewModel
{
    /// <summary>
    /// HTTP status code rendered by the error page.
    /// </summary>
    public int HttpStatusCode { get; set; }

    /// <summary>
    /// Converted error information. Its <c>Message</c>/<c>Details</c> are only displayed by
    /// the default views when <see cref="IsUserFriendly"/> is <c>true</c>.
    /// </summary>
    public RemoteServiceErrorInfo? ErrorInfo { get; set; }

    /// <summary>
    /// Indicates that the exception carries a safe user-facing message
    /// (for example <c>UserFriendlyException</c> or another business exception).
    /// </summary>
    public bool IsUserFriendly { get; set; }
}
