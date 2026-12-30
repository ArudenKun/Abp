namespace Volo.Abp.AspNet;

/// <summary>
/// General options for the ASP.NET (OWIN / .NET Framework) integration.
/// </summary>
public class AbpAspNetOptions
{
    /// <summary>
    /// Modern ABP behavior is used by default: results are returned as-is and errors are
    /// serialized as <c>RemoteServiceErrorResponse</c> (<c>{ "error": { ... } }</c>).
    /// <para>
    /// Set to <c>true</c> to opt in to the legacy ABP envelope (<c>AjaxResponse</c> for results and
    /// <c>ErrorInfo</c> for errors). This is intended as a migration bridge for existing front-ends.
    /// </para>
    /// Default: false.
    /// </summary>
    public bool UseLegacyAjaxResponse { get; set; }
}
