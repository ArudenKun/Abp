using System.Collections.Generic;
using System.Reflection;

namespace Volo.Abp.AspNet.WebApi;

/// <summary>
/// Options for the ABP ASP.NET Web API 2 integration.
/// </summary>
public class AbpAspNetWebApiOptions
{
    /// <summary>
    /// Enables Web API controller authorization (both <see cref="Authorization.AbpApiAuthorizeAttribute"/>
    /// permissions and modern <c>IAuthorizeData</c> attributes).
    /// Default: true.
    /// </summary>
    public bool EnableAuthorization { get; set; } = true;

    /// <summary>
    /// Enables model state and action argument validation for Web API actions.
    /// Default: true.
    /// </summary>
    public bool EnableValidation { get; set; } = true;

    /// <summary>
    /// Enables Web API action auditing.
    /// Default: true.
    /// </summary>
    public bool EnableAuditing { get; set; } = true;

    /// <summary>
    /// Enables the action unit of work filter.
    /// Default: true.
    /// </summary>
    public bool EnableUnitOfWork { get; set; } = true;

    /// <summary>
    /// Enables ABP exception handling for Web API actions.
    /// Default: true.
    /// </summary>
    public bool EnableExceptionHandling { get; set; } = true;

    /// <summary>
    /// Enables the ASP.NET Boilerplate compatible dynamic service route
    /// <c>api/services/{rootPath}/{controller}/{action}</c> in addition to RESTful conventional routes.
    /// Default: true.
    /// </summary>
    public bool EnableLegacyDynamicApiRoute { get; set; } = true;

    /// <summary>
    /// Configures conventional HTTP API controllers for application services.
    /// </summary>
    public AbpConventionalControllerOptions ConventionalControllers { get; } = new();
}

/// <summary>
/// Options for exposing <see cref="Volo.Abp.Application.Services.IApplicationService"/> /
/// <see cref="Volo.Abp.IRemoteService"/> implementations as conventional Web API 2 endpoints.
/// </summary>
public class AbpConventionalControllerOptions
{
    public List<ConventionalControllerSetting> ConventionalControllerSettings { get; } = new();

    public AbpConventionalControllerOptions Create(
        Assembly assembly,
        System.Action<ConventionalControllerSetting>? optionsAction = null)
    {
        Check.NotNull(assembly, nameof(assembly));

        var setting = new ConventionalControllerSetting(assembly);
        optionsAction?.Invoke(setting);
        ConventionalControllerSettings.Add(setting);
        return this;
    }
}

/// <summary>
/// Per-assembly settings for conventional Web API 2 controller generation.
/// </summary>
public class ConventionalControllerSetting
{
    public Assembly Assembly { get; }

    public string RootPath { get; set; } = "app";

    public string RemoteServiceName { get; set; } = "Default";

    /// <summary>
    /// Enables generation of dynamic JavaScript client proxies for services from this assembly.
    /// Default: true.
    /// </summary>
    public bool EnableProxyScripting { get; set; } = true;

    /// <summary>
    /// Proxy namespace format. Supported tokens: {rootPath}, {controllerName}, {controller}.
    /// Default: <c>abp.services.{rootPath}.{controllerName}</c> (legacy ABP compatible).
    /// </summary>
    public string ProxyNamespaceFormat { get; set; } = "abp.services.{rootPath}.{controllerName}";

    public System.Func<System.Type, bool>? TypePredicate { get; set; }

    public ConventionalControllerSetting(Assembly assembly)
    {
        Assembly = Check.NotNull(assembly, nameof(assembly));
    }
}
