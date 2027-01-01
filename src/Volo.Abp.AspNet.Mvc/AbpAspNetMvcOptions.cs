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
    /// Enables friendly HTML error and not-found pages for non-JSON MVC requests.
    /// The application should provide <see cref="ErrorViewPath"/> and <see cref="NotFoundViewPath"/>.
    /// Default: true.
    /// </summary>
    public bool EnableHtmlErrorPages { get; set; } = true;

    /// <summary>
    /// View rendered for unhandled HTML exceptions and server errors.
    /// Default: "~/Views/Shared/Error.cshtml".
    /// </summary>
    public string ErrorViewPath { get; set; } = "~/Views/Shared/Error.cshtml";

    /// <summary>
    /// View rendered for HTML not-found responses.
    /// Default: "~/Views/Shared/NotFound.cshtml".
    /// </summary>
    public string NotFoundViewPath { get; set; } = "~/Views/Shared/NotFound.cshtml";

    /// <summary>
    /// MVC route transferred to when an unhandled exception occurs outside MVC filters.
    /// Default: "/Error".
    /// </summary>
    public string ErrorPagePath { get; set; } = "/Error";

    /// <summary>
    /// MVC route transferred to when a missing controller or action produces an HTML 404 outside MVC filters.
    /// Default: "/Error/NotFound".
    /// </summary>
    public string NotFoundPagePath { get; set; } = "/Error/NotFound";

    /// <summary>
    /// Application name exposed to the client through the ABP application configuration script.
    /// Default: "SampleApp".
    /// </summary>
    public string ApplicationName { get; set; } = "SampleApp";
}
