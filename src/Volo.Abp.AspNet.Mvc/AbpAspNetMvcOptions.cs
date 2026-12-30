namespace Volo.Abp.AspNet.Mvc;

/// <summary>
/// Options for the ABP ASP.NET MVC 5 integration.
/// </summary>
public class AbpAspNetMvcOptions
{
    /// <summary>
    /// Enables MVC controller authorization (both <see cref="Authorization.AbpMvcAuthorizeAttribute"/>
    /// permissions and modern <c>IAuthorizeData</c> attributes).
    /// Default: true.
    /// </summary>
    public bool EnableAuthorization { get; set; } = true;

    /// <summary>
    /// Enables model state and action argument validation for controller actions.
    /// Default: true.
    /// </summary>
    public bool EnableValidation { get; set; } = true;

    /// <summary>
    /// Enables MVC action auditing. The request level auditing scope is created by the OWIN auditing middleware.
    /// Default: true.
    /// </summary>
    public bool EnableAuditing { get; set; } = true;

    /// <summary>
    /// Enables auditing of child actions.
    /// Default: false (same as legacy ABP MVC).
    /// </summary>
    public bool EnableAuditingForChildActions { get; set; }

    /// <summary>
    /// Enables the action unit of work filter. Actions can still disable it with
    /// <see cref="Volo.Abp.Uow.UnitOfWorkAttribute.IsDisabled"/>.
    /// Default: true.
    /// </summary>
    public bool EnableUnitOfWork { get; set; } = true;

    /// <summary>
    /// Enables ABP exception handling for JSON / AJAX actions.
    /// Default: true.
    /// </summary>
    public bool EnableExceptionHandling { get; set; } = true;

    /// <summary>
    /// Application name exposed to the client through the ABP application configuration script.
    /// Default: "SampleApp".
    /// </summary>
    public string ApplicationName { get; set; } = "SampleApp";
}
