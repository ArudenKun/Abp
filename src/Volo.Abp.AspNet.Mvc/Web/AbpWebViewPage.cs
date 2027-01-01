using System;
using System.Globalization;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc.Web;

/// <summary>
/// Base Razor view page that makes <see cref="WebViewPage.Url"/> culture-aware when
/// route-based localization is enabled and provides the protected <c>L</c>/<c>Ls</c>
/// localization helpers.
/// </summary>
public abstract class AbpWebViewPage : WebViewPage
{
    private IStringLocalizer? _localizer;
    private Type? _localizationResource;
    private string? _localizationSourceName;

    public new UrlHelper Url
    {
        get
        {
            var urlHelper = base.Url;
            var requestContext = ViewContext?.RequestContext;
            if (urlHelper == null)
            {
                if (requestContext == null)
                {
                    return base.Url;
                }

                urlHelper = new UrlHelper(requestContext, RouteTable.Routes);
                base.Url = urlHelper;
            }

            var wrapped = Localization.AbpCultureUrlHelper.Wrap(
                urlHelper,
                requestContext,
                ViewContext?.HttpContext
            );
            if (!ReferenceEquals(urlHelper, wrapped))
            {
                base.Url = wrapped;
            }

            return wrapped;
        }
        set => base.Url = value;
    }

    /// <summary>
    /// The localization resource type used by the protected <c>L(...)</c> methods.
    /// When not set, <see cref="AbpLocalizationOptions.DefaultResourceType"/> is used.
    /// </summary>
    protected Type? LocalizationResource
    {
        get => _localizationResource;
        set
        {
            _localizationResource = value;
            _localizer = null;
        }
    }

    /// <summary>
    /// Legacy localization source name. When set, it is used instead of <see cref="LocalizationResource"/>.
    /// </summary>
    protected string? LocalizationSourceName
    {
        get => _localizationSourceName;
        set
        {
            _localizationSourceName = value;
            _localizer = null;
        }
    }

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
        var stringLocalizerFactory = AbpWebViewPageLocalization.GetStringLocalizerFactory(ViewContext?.HttpContext);
        return AbpWebViewPageLocalization.CreateLocalizer(
            stringLocalizerFactory,
            LocalizationResource,
            LocalizationSourceName
        );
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
        return AbpWebViewPageLocalization.Localize(Localizer, culture, name, Array.Empty<object>());
    }

    /// <summary>
    /// Gets localized string for the given key name and specified culture with format arguments.
    /// </summary>
    protected virtual string L(string name, CultureInfo culture, params object[] args)
    {
        return AbpWebViewPageLocalization.Localize(Localizer, culture, name, args);
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and current culture.
    /// </summary>
    protected virtual string Ls(string sourceName, string name)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            null,
            name,
            Array.Empty<object>()
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and current culture with format arguments.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, params object[] args)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            null,
            name,
            args
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and specified culture.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, CultureInfo culture)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            culture,
            name,
            Array.Empty<object>()
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and specified culture with format arguments.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, CultureInfo culture, params object[] args)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            culture,
            name,
            args
        );
    }
}

/// <summary>
/// Strongly typed base Razor view page that makes <see cref="WebViewPage{TModel}.Url"/>
/// culture-aware when route-based localization is enabled and provides the protected
/// <c>L</c>/<c>Ls</c> localization helpers.
/// </summary>
public abstract class AbpWebViewPage<TModel> : WebViewPage<TModel>
{
    private IStringLocalizer? _localizer;
    private Type? _localizationResource;
    private string? _localizationSourceName;

    public new UrlHelper Url
    {
        get
        {
            var urlHelper = base.Url;
            var requestContext = ViewContext?.RequestContext;
            if (urlHelper == null)
            {
                if (requestContext == null)
                {
                    return base.Url;
                }

                urlHelper = new UrlHelper(requestContext, RouteTable.Routes);
                base.Url = urlHelper;
            }

            var wrapped = Localization.AbpCultureUrlHelper.Wrap(
                urlHelper,
                requestContext,
                ViewContext?.HttpContext
            );
            if (!ReferenceEquals(urlHelper, wrapped))
            {
                base.Url = wrapped;
            }

            return wrapped;
        }
        set => base.Url = value;
    }

    /// <summary>
    /// The localization resource type used by the protected <c>L(...)</c> methods.
    /// When not set, <see cref="AbpLocalizationOptions.DefaultResourceType"/> is used.
    /// </summary>
    protected Type? LocalizationResource
    {
        get => _localizationResource;
        set
        {
            _localizationResource = value;
            _localizer = null;
        }
    }

    /// <summary>
    /// Legacy localization source name. When set, it is used instead of <see cref="LocalizationResource"/>.
    /// </summary>
    protected string? LocalizationSourceName
    {
        get => _localizationSourceName;
        set
        {
            _localizationSourceName = value;
            _localizer = null;
        }
    }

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
        var stringLocalizerFactory = AbpWebViewPageLocalization.GetStringLocalizerFactory(ViewContext?.HttpContext);
        return AbpWebViewPageLocalization.CreateLocalizer(
            stringLocalizerFactory,
            LocalizationResource,
            LocalizationSourceName
        );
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
        return AbpWebViewPageLocalization.Localize(Localizer, culture, name, Array.Empty<object>());
    }

    /// <summary>
    /// Gets localized string for the given key name and specified culture with format arguments.
    /// </summary>
    protected virtual string L(string name, CultureInfo culture, params object[] args)
    {
        return AbpWebViewPageLocalization.Localize(Localizer, culture, name, args);
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and current culture.
    /// </summary>
    protected virtual string Ls(string sourceName, string name)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            null,
            name,
            Array.Empty<object>()
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and current culture with format arguments.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, params object[] args)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            null,
            name,
            args
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and specified culture.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, CultureInfo culture)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            culture,
            name,
            Array.Empty<object>()
        );
    }

    /// <summary>
    /// Gets localized string from the given source name for the given key name and specified culture with format arguments.
    /// </summary>
    protected virtual string Ls(string sourceName, string name, CultureInfo culture, params object[] args)
    {
        return AbpWebViewPageLocalization.LocalizeFromSource(
            ViewContext?.HttpContext,
            sourceName,
            culture,
            name,
            args
        );
    }
}

internal static class AbpWebViewPageLocalization
{
    public static IStringLocalizerFactory GetStringLocalizerFactory(HttpContextBase? httpContext)
    {
        var services = AbpMvcRequestServicesHelper.GetRequestServices(httpContext);
        if (services == null)
        {
            throw new AbpException(
                "Could not resolve request services to localize the view. " +
                "Make sure the ABP OWIN request scope middleware (app.UseAbp()) is running."
            );
        }

        return services.GetRequiredService<IStringLocalizerFactory>();
    }

    public static IStringLocalizer CreateLocalizer(
        IStringLocalizerFactory stringLocalizerFactory,
        Type? localizationResource,
        string? localizationSourceName)
    {
        if (!string.IsNullOrWhiteSpace(localizationSourceName))
        {
            var namedLocalizer = stringLocalizerFactory.CreateByResourceNameOrNull(localizationSourceName!);
            if (namedLocalizer != null)
            {
                return namedLocalizer;
            }

            throw new AbpException(
                $"Could not find a localization resource for the source name '{localizationSourceName}'."
            );
        }

        if (localizationResource != null)
        {
            return stringLocalizerFactory.Create(localizationResource);
        }

        var defaultLocalizer = stringLocalizerFactory.CreateDefaultOrNull();
        if (defaultLocalizer == null)
        {
            throw new AbpException(
                "Set LocalizationResource or define the default localization resource type " +
                $"(by configuring {nameof(AbpLocalizationOptions)}.{nameof(AbpLocalizationOptions.DefaultResourceType)}) " +
                "to be able to localize strings in the view."
            );
        }

        return defaultLocalizer;
    }

    public static string Localize(
        IStringLocalizer localizer,
        CultureInfo culture,
        string name,
        object[] args)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = culture;
            return args.Length == 0 ? localizer[name].Value : localizer[name, args].Value;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    public static string LocalizeFromSource(
        HttpContextBase? httpContext,
        string sourceName,
        CultureInfo? culture,
        string name,
        object[] args)
    {
        var stringLocalizerFactory = GetStringLocalizerFactory(httpContext);
        var localizer = stringLocalizerFactory.CreateByResourceNameOrNull(sourceName);
        if (localizer == null)
        {
            throw new AbpException(
                $"Could not find a localization resource for the source name '{sourceName}'."
            );
        }

        if (culture != null)
        {
            return Localize(localizer, culture, name, args);
        }

        return args.Length == 0 ? localizer[name].Value : localizer[name, args].Value;
    }
}
