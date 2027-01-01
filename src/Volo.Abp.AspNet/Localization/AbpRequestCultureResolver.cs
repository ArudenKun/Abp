using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.RequestLocalization;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace Volo.Abp.AspNet.Localization;

/// <summary>
/// Default <see cref="IAbpRequestCultureResolver"/>.
/// Resolution order (modern ABP request localization order, with the legacy header source added):
/// query string, header, cookie, <c>Accept-Language</c>, <c>Abp.Localization.DefaultLanguage</c> setting,
/// fallback (first supported language, then the configured fallback culture).
/// Candidate cultures are matched against the languages configured in <see cref="AbpLocalizationOptions"/>,
/// falling back to parent cultures (for example <c>fr-CA</c> resolves to <c>fr</c> when only <c>fr</c> is supported).
/// </summary>
public class AbpRequestCultureResolver : IAbpRequestCultureResolver, ITransientDependency
{
    protected AbpAspNetLocalizationOptions Options { get; }
    protected AbpRequestLocalizationOptions RequestLocalizationOptions { get; }
    protected ILanguageProvider LanguageProvider { get; }
    protected ISettingProvider SettingProvider { get; }

    protected virtual bool IsRouteBasedCultureEnabled =>
        Options.UseRouteBasedCulture || RequestLocalizationOptions.UseRouteBasedCulture;

    public AbpRequestCultureResolver(
        IOptions<AbpAspNetLocalizationOptions> options,
        IOptions<AbpRequestLocalizationOptions> requestLocalizationOptions,
        ILanguageProvider languageProvider,
        ISettingProvider settingProvider)
    {
        Options = options.Value;
        RequestLocalizationOptions = requestLocalizationOptions.Value;
        LanguageProvider = languageProvider;
        SettingProvider = settingProvider;
    }

    public virtual async Task<AbpRequestCultureResult> ResolveAsync(IOwinContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        var languages = await LanguageProvider.GetLanguagesAsync();

        if (Options.EnableQueryString &&
            TryResolveFromQueryString(context, languages, out var culture, out var uiCulture))
        {
            return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.QueryString);
        }

        if (IsRouteBasedCultureEnabled &&
            TryResolveFromRoute(context, languages, out culture, out uiCulture))
        {
            return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.Route);
        }

        if (Options.EnableHeader &&
            TryResolveFromName(languages, context.Request.Headers[Options.CultureName], out culture, out uiCulture))
        {
            return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.Header);
        }

        if (Options.EnableCookie &&
            TryResolveFromCookie(context, languages, out culture, out uiCulture))
        {
            return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.Cookie);
        }

        if (Options.EnableBrowserLanguage &&
            TryResolveFromBrowserLanguage(languages, context.Request.Headers["Accept-Language"], out culture, out uiCulture))
        {
            return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.BrowserLanguage);
        }

        if (Options.EnableDefaultLanguageSetting)
        {
            var defaultLanguage = await SettingProvider.GetOrNullAsync(LocalizationSettingNames.DefaultLanguage);
            if (TryResolveFromSetting(languages, defaultLanguage, out culture, out uiCulture))
            {
                return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.DefaultLanguageSetting);
            }
        }

        ResolveFallback(languages, out culture, out uiCulture);
        return new AbpRequestCultureResult(culture, uiCulture, AbpRequestCultureSource.Fallback);
    }

    public virtual async Task<CultureInfo?> ResolveCultureAsync(
        string? name,
        bool uiCulture = false)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var languages = await LanguageProvider.GetLanguagesAsync();
        var candidate = name!.Trim();

        if (languages.Count == 0)
        {
            return TryGetCulture(candidate, out var parsedCulture)
                ? parsedCulture
                : null;
        }

        for (var depth = 0; !string.IsNullOrWhiteSpace(candidate) && depth < 8; depth++)
        {
            var language = languages.FirstOrDefault(l =>
                string.Equals(
                    uiCulture ? l.UiCultureName : l.CultureName,
                    candidate,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (language != null)
            {
                return CultureInfo.GetCultureInfo(
                    uiCulture ? language.UiCultureName : language.CultureName
                );
            }

            if (string.IsNullOrWhiteSpace(candidate))
            {
                return null;
            }

            candidate = GetParentCultureName(candidate);
        }

        return null;
    }

    protected virtual bool TryResolveFromQueryString(
        IOwinContext context,
        IReadOnlyList<LanguageInfo> languages,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        if (!string.IsNullOrWhiteSpace(Options.CultureName) &&
            !string.Equals(Options.CultureName, "culture", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(Options.CultureName, "ui-culture", StringComparison.OrdinalIgnoreCase) &&
            TryResolveFromSetting(
                languages,
                context.Request.Query.Get(Options.CultureName),
                out culture,
                out uiCulture))
        {
            return true;
        }

        var cultureName = context.Request.Query.Get("culture");
        var uiCultureName = context.Request.Query.Get("ui-culture");
        if (string.IsNullOrWhiteSpace(cultureName) &&
            string.IsNullOrWhiteSpace(uiCultureName))
        {
            culture = null!;
            uiCulture = null!;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(cultureName) &&
            !string.IsNullOrWhiteSpace(uiCultureName))
        {
            if (TryResolveCultureName(languages, cultureName, out var resolvedCulture) &&
                TryResolveUiCultureName(languages, uiCultureName, out var resolvedUiCulture))
            {
                culture = resolvedCulture;
                uiCulture = resolvedUiCulture;
                return true;
            }
        }

        if (!string.IsNullOrWhiteSpace(cultureName) &&
            TryResolveFromName(languages, cultureName, out culture, out uiCulture))
        {
            if (!string.IsNullOrWhiteSpace(uiCultureName) &&
                TryResolveUiCultureName(languages, uiCultureName, out var resolvedUiCulture))
            {
                uiCulture = resolvedUiCulture;
            }

            return true;
        }

        if (!string.IsNullOrWhiteSpace(uiCultureName) &&
            TryResolveUiCultureName(languages, uiCultureName, out uiCulture))
        {
            ResolveFallback(languages, out culture, out _);
            return true;
        }

        culture = null!;
        uiCulture = null!;
        return false;
    }

    protected virtual bool TryResolveFromRoute(
        IOwinContext context,
        IReadOnlyList<LanguageInfo> languages,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        culture = null!;
        uiCulture = null!;

        var routeCulture = GetRouteCulture(context);
        if (string.IsNullOrWhiteSpace(routeCulture) || languages.Count == 0)
        {
            return false;
        }

        var language = languages.FirstOrDefault(l =>
            string.Equals(l.CultureName, routeCulture, StringComparison.OrdinalIgnoreCase)
        );
        if (language == null)
        {
            return false;
        }

        culture = CultureInfo.GetCultureInfo(language.CultureName);
        uiCulture = CultureInfo.GetCultureInfo(language.UiCultureName);
        return true;
    }

    protected virtual string? GetRouteCulture(IOwinContext context)
    {
        try
        {
            var routeValues = HttpContext.Current?
                .Request?
                .RequestContext?
                .RouteData?
                .Values;
            if (routeValues != null &&
                routeValues["culture"] is string routeCulture &&
                !string.IsNullOrWhiteSpace(routeCulture))
            {
                return routeCulture;
            }
        }
        catch
        {
            // HttpContext.Current may be unavailable in non-hosted tests.
        }

        var path = context.Request.Path.HasValue ? context.Request.Path.Value : null;
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var trimmed = path!.TrimStart('/');
        var slashIndex = trimmed.IndexOf('/');
        var segment = slashIndex >= 0
            ? trimmed.Substring(0, slashIndex)
            : trimmed;
        return string.IsNullOrWhiteSpace(segment) ? null : segment;
    }

    protected virtual bool TryResolveFromCookie(
        IOwinContext context,
        IReadOnlyList<LanguageInfo> languages,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        if (TryResolveFromSetting(
                languages,
                context.Request.Cookies[Options.CultureName],
                out culture,
                out uiCulture))
        {
            return true;
        }

        var aspNetCoreCookie = context.Request.Cookies[
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName
        ];
        if (!AbpRequestCultureCookieHelper.TryParseAspNetCoreCookie(
                aspNetCoreCookie,
                out var cultureName,
                out var uiCultureName))
        {
            culture = null!;
            uiCulture = null!;
            return false;
        }

        if (!string.IsNullOrWhiteSpace(cultureName) &&
            !string.IsNullOrWhiteSpace(uiCultureName) &&
            TryResolveCultureName(languages, cultureName, out var resolvedCulture) &&
            TryResolveUiCultureName(languages, uiCultureName, out var resolvedUiCulture))
        {
            culture = resolvedCulture;
            uiCulture = resolvedUiCulture;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(cultureName) &&
            TryResolveFromName(languages, cultureName, out culture, out uiCulture))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(uiCultureName) &&
            TryResolveUiCultureName(languages, uiCultureName, out uiCulture))
        {
            culture = uiCulture;
            return true;
        }

        culture = null!;
        uiCulture = null!;
        return false;
    }

    protected virtual bool TryResolveFromName(
        IReadOnlyList<LanguageInfo> languages,
        string? name,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        culture = null!;
        uiCulture = null!;

        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        name = name!.Trim();

        if (languages.Count == 0)
        {
            if (!TryGetCulture(name, out var parsedCulture))
            {
                return false;
            }

            culture = parsedCulture!;
            uiCulture = parsedCulture!;
            return true;
        }

        var candidate = name;
        for (var depth = 0; !string.IsNullOrWhiteSpace(candidate) && depth < 8; depth++)
        {
            var language = languages.FirstOrDefault(l =>
                string.Equals(l.CultureName, candidate, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(l.UiCultureName, candidate, StringComparison.OrdinalIgnoreCase));

            if (language != null)
            {
                culture = CultureInfo.GetCultureInfo(language.CultureName);
                uiCulture = CultureInfo.GetCultureInfo(language.UiCultureName);
                return true;
            }

            if (string.IsNullOrWhiteSpace(candidate))
            {
                return false;
            }

            candidate = GetParentCultureName(candidate);
        }

        return false;
    }

    protected virtual bool TryResolveFromSetting(
        IReadOnlyList<LanguageInfo> languages,
        string? settingValue,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        culture = null!;
        uiCulture = null!;

        if (string.IsNullOrWhiteSpace(settingValue))
        {
            return false;
        }

        var value = settingValue!.Trim();
        try
        {
            value = Uri.UnescapeDataString(value);
        }
        catch (UriFormatException)
        {
            // Keep the raw value when it is not URL encoded.
        }

        var parts = value.Split(';');
        if (parts.Length == 1)
        {
            return TryResolveFromName(languages, parts[0], out culture, out uiCulture);
        }

        if (parts.Length == 2 &&
            TryResolveCultureName(languages, parts[0], out var resolvedCulture) &&
            TryResolveUiCultureName(languages, parts[1], out var resolvedUiCulture))
        {
            culture = resolvedCulture;
            uiCulture = resolvedUiCulture;
            return true;
        }

        return false;
    }

    protected virtual bool TryResolveCultureName(
        IReadOnlyList<LanguageInfo> languages,
        string? name,
        out CultureInfo culture)
    {
        return TryResolveLanguagePart(languages, name, language => language.CultureName, out culture);
    }

    protected virtual bool TryResolveUiCultureName(
        IReadOnlyList<LanguageInfo> languages,
        string? name,
        out CultureInfo culture)
    {
        return TryResolveLanguagePart(languages, name, language => language.UiCultureName, out culture);
    }

    private static bool TryResolveLanguagePart(
        IReadOnlyList<LanguageInfo> languages,
        string? name,
        Func<LanguageInfo, string> selector,
        out CultureInfo culture)
    {
        culture = null!;

        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        name = name!.Trim();

        if (languages.Count == 0)
        {
            if (!TryGetCulture(name, out var parsedCulture))
            {
                return false;
            }

            culture = parsedCulture!;
            return true;
        }

        var candidate = name;
        for (var depth = 0; !string.IsNullOrWhiteSpace(candidate) && depth < 8; depth++)
        {
            var language = languages.FirstOrDefault(l =>
                string.Equals(selector(l), candidate, StringComparison.OrdinalIgnoreCase));

            if (language != null)
            {
                culture = CultureInfo.GetCultureInfo(selector(language));
                return true;
            }

            if (string.IsNullOrWhiteSpace(candidate))
            {
                return false;
            }

            candidate = GetParentCultureName(candidate);
        }

        return false;
    }

    protected virtual bool TryResolveFromBrowserLanguage(
        IReadOnlyList<LanguageInfo> languages,
        string? acceptLanguageHeader,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        culture = null!;
        uiCulture = null!;

        if (string.IsNullOrWhiteSpace(acceptLanguageHeader))
        {
            return false;
        }

        var entries = new List<AcceptLanguageEntry>();
        var index = 0;

        foreach (var rawEntry in acceptLanguageHeader!.Split(','))
        {
            index++;
            var parts = rawEntry.Split(';');
            var name = parts[0].Trim();
            if (name.Length == 0 || name == "*")
            {
                continue;
            }

            var quality = 1d;
            for (var i = 1; i < parts.Length; i++)
            {
                var parameter = parts[i].Trim();
                if (parameter.StartsWith("q=", StringComparison.OrdinalIgnoreCase) &&
                    double.TryParse(parameter.Substring(2), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsedQuality))
                {
                    quality = parsedQuality;
                }
            }

            if (quality > 0)
            {
                entries.Add(new AcceptLanguageEntry(name, quality, index));
            }
        }

        foreach (var entry in entries.OrderByDescending(e => e.Quality).ThenBy(e => e.Index))
        {
            if (TryResolveFromName(languages, entry.Name, out culture, out uiCulture))
            {
                return true;
            }
        }

        return false;
    }

    protected virtual void ResolveFallback(
        IReadOnlyList<LanguageInfo> languages,
        out CultureInfo culture,
        out CultureInfo uiCulture)
    {
        var firstLanguage = languages.FirstOrDefault();
        if (firstLanguage != null)
        {
            culture = CultureInfo.GetCultureInfo(firstLanguage.CultureName);
            uiCulture = CultureInfo.GetCultureInfo(firstLanguage.UiCultureName);
            return;
        }

        if (TryGetCulture(Options.FallbackCulture, out var fallbackCulture))
        {
            culture = fallbackCulture!;
            uiCulture = fallbackCulture!;
            return;
        }

        var invariantFallback = CultureInfo.GetCultureInfo(AbpAspNetConsts.DefaultFallbackCulture);
        culture = invariantFallback;
        uiCulture = invariantFallback;
    }

    private static string? GetParentCultureName(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return null;
        }

        try
        {
            var parent = CultureInfo.GetCultureInfo(cultureName).Parent;
            return parent.Name.Length == 0 ? null : parent.Name;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static bool TryGetCulture(string? name, out CultureInfo? culture)
    {
        culture = null;

        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        try
        {
            culture = CultureInfo.GetCultureInfo(name!.Trim());
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private readonly struct AcceptLanguageEntry
    {
        public string Name { get; }
        public double Quality { get; }
        public int Index { get; }

        public AcceptLanguageEntry(string name, double quality, int index)
        {
            Name = name;
            Quality = quality;
            Index = index;
        }
    }
}
