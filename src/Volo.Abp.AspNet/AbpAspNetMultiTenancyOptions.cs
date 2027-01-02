namespace Volo.Abp.AspNet;

/// <summary>
/// Options for resolving the current tenant from an OWIN request.
/// </summary>
public class AbpAspNetMultiTenancyOptions
{
    /// <summary>
    /// Query string, route, header and cookie key used to resolve the tenant identifier or name.
    /// Default: "__tenant" (modern ABP default).
    /// </summary>
    public string TenantIdResolveKey { get; set; } = AbpAspNetConsts.DefaultTenantIdResolveKey;

    /// <summary>
    /// Semicolon separated list of domain formats used to resolve the tenant name from the host name.
    /// A dynamic part is written in curly braces, e.g. <c>{0}.example.com</c> or <c>{TENANT}.example.com</c>.
    /// <para>Example: <c>{0}.example.com;{0}.example.org</c></para>
    /// </summary>
    public string? DomainFormat { get; set; }

    /// <summary>Default: true.</summary>
    public bool EnableQueryStringResolution { get; set; } = true;

    /// <summary>Default: true.</summary>
    public bool EnableRouteResolution { get; set; } = true;

    /// <summary>Default: true.</summary>
    public bool EnableHeaderResolution { get; set; } = true;

    /// <summary>Default: true.</summary>
    public bool EnableCookieResolution { get; set; } = true;

    /// <summary>Default: true. Only effective when <see cref="DomainFormat"/> is configured.</summary>
    public bool EnableDomainResolution { get; set; } = true;
}
