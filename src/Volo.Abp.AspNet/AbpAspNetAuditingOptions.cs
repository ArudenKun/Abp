using System.Collections.Generic;

namespace Volo.Abp.AspNet;

/// <summary>
/// Options for ASP.NET (OWIN) request auditing.
/// </summary>
public class AbpAspNetAuditingOptions
{
    /// <summary>
    /// Request paths starting with one of these values are ignored by the OWIN auditing middleware.
    /// </summary>
    public List<string> IgnoredUrls { get; } = new List<string>();
}
