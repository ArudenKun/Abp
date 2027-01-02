using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.DependencyInjection;
using Volo.Abp.AspNet.Mvc.ExceptionHandling;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.AspNet.Mvc.Results;
using Volo.Abp.AspNet.Mvc.UI.Alerts;
using Volo.Abp.AspNet.Mvc.UI.Theme.Shared;
using Volo.Abp.AspNet.Mvc.Validation;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Json;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.UI.Navigation.Urls;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Controllers;

/// <summary>
/// Base class for ASP.NET MVC 5 controllers in an ABP application.
/// Provides lazy access to ABP services, localization helpers and JSON result helpers that
/// respect <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/>.
/// </summary>
public abstract class AbpController : Controller, IValidationEnabled
{
    public IAbpLazyServiceProvider LazyServiceProvider { get; set; } = default!;

    protected override void Initialize(RequestContext requestContext)
    {
        base.Initialize(requestContext);

        Url = AbpCultureUrlHelper.Wrap(
            Url,
            requestContext,
            requestContext.HttpContext
        );
    }

    protected override IActionInvoker CreateActionInvoker()
    {
        return new AbpMvcActionInvoker();
    }

    protected IUnitOfWorkManager UnitOfWorkManager =>
        LazyServiceProvider.LazyGetRequiredService<IUnitOfWorkManager>();

    protected IUnitOfWork? CurrentUnitOfWork => LazyServiceProvider.LazyGetService<IUnitOfWorkManager>()?.Current;

    protected ICurrentUser CurrentUser =>
        LazyServiceProvider.LazyGetRequiredService<ICurrentUser>();

    protected ICurrentTenant CurrentTenant =>
        LazyServiceProvider.LazyGetRequiredService<ICurrentTenant>();

    protected IClock Clock =>
        LazyServiceProvider.LazyGetRequiredService<IClock>();

    protected IPermissionChecker PermissionChecker =>
        LazyServiceProvider.LazyGetRequiredService<IPermissionChecker>();

    protected IStringLocalizerFactory StringLocalizerFactory =>
        LazyServiceProvider.LazyGetRequiredService<IStringLocalizerFactory>();

    protected ILoggerFactory LoggerFactory =>
        LazyServiceProvider.LazyGetRequiredService<ILoggerFactory>();

    protected ILogger Logger =>
        LazyServiceProvider.LazyGetService<ILogger>(provider =>
            LoggerFactory?.CreateLogger(GetType().FullName ?? GetType().Name)
            ?? NullLogger.Instance);

    protected IAbpMvcModelStateValidator ModelValidator =>
        LazyServiceProvider.LazyGetRequiredService<IAbpMvcModelStateValidator>();

    protected AlertList Alerts =>
        LazyServiceProvider.LazyGetRequiredService<IAlertManager>().Alerts;

    protected IPageLayout PageLayout =>
        LazyServiceProvider.LazyGetRequiredService<IPageLayout>();

    protected bool IsLegacyAjaxResponseEnabled
    {
        get
        {
            var options = LazyServiceProvider.LazyGetService<IOptions<AbpAspNetOptions>>();
            return options?.Value.UseLegacyAjaxResponse ?? false;
        }
    }

    /// <summary>
    /// The localization resource type used by the protected <c>L(...)</c> methods.
    /// </summary>
    protected Type? LocalizationResource { get; set; } = typeof(DefaultResource);

    /// <summary>
    /// Legacy localization source name. When set, it is used instead of <see cref="LocalizationResource"/>.
    /// </summary>
    protected string? LocalizationSourceName { get; set; }

    private IStringLocalizer? _localizer;

    protected IStringLocalizer Localizer
    {
        get
        {
            if (_localizer == null)
            {
                _localizer = CreateLocalizer();
            }

            return _localizer;
        }
    }

    protected virtual IStringLocalizer CreateLocalizer()
    {
        if (!string.IsNullOrWhiteSpace(LocalizationSourceName))
        {
            var namedLocalizer = StringLocalizerFactory.CreateByResourceNameOrNull(LocalizationSourceName!);
            if (namedLocalizer != null)
            {
                return namedLocalizer;
            }

            throw new AbpException(
                $"Could not find a localization resource for the source name '{LocalizationSourceName}'."
            );
        }

        if (LocalizationResource != null)
        {
            return StringLocalizerFactory.Create(LocalizationResource);
        }

        var defaultLocalizer = StringLocalizerFactory.CreateDefaultOrNull();
        if (defaultLocalizer == null)
        {
            throw new AbpException(
                $"Set {nameof(LocalizationResource)} or define the default localization resource type " +
                $"(by configuring {nameof(AbpLocalizationOptions)}.{nameof(AbpLocalizationOptions.DefaultResourceType)}) " +
                "to be able to localize strings in the controller."
            );
        }

        return defaultLocalizer;
    }

    /// <summary>
    /// Gets localized string for the given key name and current culture.
    /// </summary>
    protected virtual string L(string name)
    {
        return Localizer[name].Value;
    }

    /// <summary>
    /// Gets localized string for the given key name and current culture with format arguments.
    /// </summary>
    protected virtual string L(string name, params object[] args)
    {
        return Localizer[name, args].Value;
    }

    /// <summary>
    /// Gets localized string for the given key name and specified culture.
    /// </summary>
    protected virtual string L(string name, CultureInfo culture)
    {
        return Localize(culture, name, Array.Empty<object>());
    }

    /// <summary>
    /// Gets localized string for the given key name and specified culture with format arguments.
    /// </summary>
    protected virtual string L(string name, CultureInfo culture, params object[] args)
    {
        return Localize(culture, name, args);
    }

    private string Localize(CultureInfo culture, string name, object[] args)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = culture;
            return args.Length == 0 ? Localizer[name].Value : Localizer[name, args].Value;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    protected Task<bool> IsGrantedAsync(string permissionName)
    {
        return PermissionChecker.IsGrantedAsync(permissionName);
    }

    /// <summary>
    /// Checks whether an external redirect URL is allowed by <see cref="IAppUrlProvider"/>.
    /// </summary>
    protected virtual async Task<bool> IsRedirectAllowedUrlAsync(string url)
    {
        Check.NotNullOrWhiteSpace(url, nameof(url));

        var appUrlProvider = LazyServiceProvider.LazyGetService<IAppUrlProvider>();
        return appUrlProvider != null && await appUrlProvider.IsRedirectAllowedUrlAsync(url);
    }

    /// <summary>
    /// Resolves an action URL, preferring the configured "MVC" application root URL
    /// from <see cref="IAppUrlProvider"/> and falling back to the current request URL.
    /// </summary>
    protected virtual async Task<string?> GetAbsoluteActionUrlAsync(
        string actionName,
        string controllerName,
        object? routeValues = null)
    {
        Check.NotNullOrWhiteSpace(actionName, nameof(actionName));
        Check.NotNullOrWhiteSpace(controllerName, nameof(controllerName));

        var relativeUrl = Url.Action(actionName, controllerName, routeValues);
        if (!string.IsNullOrWhiteSpace(relativeUrl))
        {
            var appUrlProvider = LazyServiceProvider.LazyGetService<IAppUrlProvider>();
            if (appUrlProvider != null)
            {
                var rootUrl = await appUrlProvider.GetUrlOrNullAsync("MVC");
                if (!string.IsNullOrWhiteSpace(rootUrl))
                {
                    var combinedUrl =
                        rootUrl!.TrimEnd('/') + "/" + relativeUrl!.TrimStart('/');
                    return await appUrlProvider.NormalizeUrlAsync(combinedUrl);
                }
            }
        }

        return Url.Action(
            actionName,
            controllerName,
            routeValues,
            Request?.Url?.Scheme ?? "http"
        );
    }

    protected virtual void ValidateModel()
    {
        ModelValidator.Validate(ModelState);
    }

    /// <summary>
    /// Overrides the default MVC JSON result to use ABP's JSON serializer and to honor
    /// <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/>.
    /// </summary>
    protected override JsonResult Json(
        object data,
        string contentType,
        Encoding contentEncoding,
        JsonRequestBehavior behavior)
    {
        return AbpJson(data, contentType, contentEncoding, behavior, wrapResult: null);
    }

    /// <summary>
    /// Creates an <see cref="AbpJsonResult"/>.
    /// </summary>
    /// <param name="data">The data to serialize.</param>
    /// <param name="contentType">Response content type.</param>
    /// <param name="contentEncoding">Response content encoding.</param>
    /// <param name="behavior">JSON request behavior. Default: <see cref="JsonRequestBehavior.DenyGet"/>.</param>
    /// <param name="wrapResult">
    /// When <c>true</c>, wraps the data in a legacy <c>AjaxResponse</c>.
    /// When <c>false</c>, returns the data as-is.
    /// When <c>null</c> (default), uses <see cref="AbpAspNetOptions.UseLegacyAjaxResponse"/>.
    /// </param>
    /// <param name="camelCase">Camel-case JSON property names. Default: true.</param>
    /// <param name="indented">Indent JSON output. Default: false.</param>
    protected virtual AbpJsonResult AbpJson(
        object? data,
        string? contentType = null,
        Encoding? contentEncoding = null,
        JsonRequestBehavior behavior = JsonRequestBehavior.DenyGet,
        bool? wrapResult = null,
        bool camelCase = true,
        bool indented = false)
    {
        var shouldWrap = wrapResult ?? IsLegacyAjaxResponseEnabled;

        if (shouldWrap)
        {
            if (data == null)
            {
                data = new Models.AjaxResponse();
            }
            else if (!(data is Models.AjaxResponseBase))
            {
                data = new Models.AjaxResponse(data);
            }
        }

        return new AbpJsonResult
        {
            Data = data,
            ContentType = contentType,
            ContentEncoding = contentEncoding,
            JsonRequestBehavior = behavior,
            CamelCase = camelCase,
            Indented = indented,
            Serializer = LazyServiceProvider?.LazyGetService<IJsonSerializer>()
        };
    }

    protected override void OnActionExecuting(ActionExecutingContext filterContext)
    {
        EnsureLazyServiceProvider();
        base.OnActionExecuting(filterContext);

        Url = AbpCultureUrlHelper.Wrap(
            Url,
            filterContext.RequestContext,
            filterContext.HttpContext
        );
    }

    protected override void HandleUnknownAction(string actionName)
    {
        if (TryRenderNotFoundPage(actionName))
        {
            return;
        }

        base.HandleUnknownAction(actionName);
    }

    private bool TryRenderNotFoundPage(string? actionName)
    {
        var controllerContext = ControllerContext;
        var httpContext = controllerContext?.HttpContext;
        if (httpContext == null || LazyServiceProvider == null)
        {
            return false;
        }

        var options = LazyServiceProvider
            .LazyGetService<IOptions<AbpAspNetMvcOptions>>()
            ?.Value;
        if (options == null ||
            !options.EnableExceptionHandling ||
            !options.EnableHtmlErrorPages ||
            httpContext.Response?.HeadersWritten == true ||
            !AbpMvcActionHelper.IsHtmlErrorPageRequest(httpContext))
        {
            return false;
        }

        var resultFactory = LazyServiceProvider.LazyGetService<AbpMvcErrorPageResultFactory>();
        if (resultFactory == null)
        {
            return false;
        }

        Logger.LogWarning(
            "No MVC action '{ActionName}' was found on controller '{ControllerName}' for path '{RequestPath}'. Rendering the HTML 404 page.",
            actionName,
            GetType().Name,
            httpContext.Request?.Path
        );

        AbpMvcNotFoundPageRenderer.Render(this, controllerContext!, resultFactory);
        return true;
    }

    private void EnsureLazyServiceProvider()
    {
        if (LazyServiceProvider != null)
        {
            return;
        }

        var httpContext = ControllerContext?.HttpContext;
        if (httpContext == null)
        {
            return;
        }

        if (httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment &&
            environment.TryGetValue(AbpAspNetConsts.RequestServicesKey, out var value) &&
            value is IServiceProvider serviceProvider)
        {
            serviceProvider.InjectAbpProperties(this);
        }
    }
}
