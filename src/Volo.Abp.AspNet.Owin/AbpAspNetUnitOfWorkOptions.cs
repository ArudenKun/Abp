using System.Collections.Generic;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Options for the OWIN request level unit of work middleware.
/// Mirrors modern ABP's <c>AbpAspNetCoreUnitOfWorkOptions</c>.
/// </summary>
public class AbpAspNetUnitOfWorkOptions
{
    /// <summary>
    /// Request paths starting with one of these values are ignored by the OWIN unit of work middleware.
    /// </summary>
    public List<string> IgnoredUrls { get; } = new List<string>();

    /// <summary>
    /// Completes the request unit of work just before the response starts
    /// (<c>IOwinResponse.OnSendingHeaders</c>) instead of at the end of the pipeline.
    /// Default: false.
    /// </summary>
    public bool CompleteUnitOfWorkOnResponseStarting { get; set; }

    /// <summary>
    /// Request path prefixes that opt in to <see cref="CompleteUnitOfWorkOnResponseStarting"/>
    /// even when it is globally disabled.
    /// </summary>
    public List<string> CompleteUnitOfWorkOnResponseStartingUrls { get; } = new List<string>();
}
