namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Options for the ABP OWIN request pipeline registered by <c>UseAbp()</c>.
/// </summary>
public class AbpAspNetOwinOptions
{
    /// <summary>
    /// Enables the request multi-tenancy middleware. The middleware also respects
    /// <see cref="Volo.Abp.MultiTenancy.AbpMultiTenancyOptions.IsEnabled"/>.
    /// Default: true.
    /// </summary>
    public bool EnableMultiTenancy { get; set; } = true;

    /// <summary>
    /// Enables resolving and applying the request culture.
    /// Default: true.
    /// </summary>
    public bool EnableRequestLocalization { get; set; } = true;

    /// <summary>
    /// Enables request correlation ID middleware.
    /// Default: true.
    /// </summary>
    public bool EnableCorrelationId { get; set; } = true;

    /// <summary>
    /// Enables request auditing middleware. The middleware also respects
    /// <see cref="Volo.Abp.Auditing.AbpAuditingOptions.IsEnabled"/>.
    /// Default: true.
    /// </summary>
    public bool EnableAuditing { get; set; } = true;

    /// <summary>
    /// Enables the request level unit of work middleware.
    /// Default: true.
    /// </summary>
    public bool EnableUnitOfWork { get; set; } = true;
}
