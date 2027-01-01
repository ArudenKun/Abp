using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Localization;
using Volo.Abp.AspNet.Mvc.Localization;
using Volo.Abp.Auditing;
using Volo.Abp.Localization;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Controllers;

/// <summary>
/// MVC 5 equivalent of modern ABP's <c>AbpLanguagesController</c>.
/// Switches the current culture via cookie and updates a culture prefix or query string in the return URL.
/// </summary>
[AllowAnonymous]
[DisableAuditing]
public class AbpLanguagesController : AbpController
{
    private readonly IAbpRequestCultureResolver _cultureResolver;
    private readonly AbpAspNetLocalizationOptions _localizationOptions;
    private readonly ILanguageProvider _languageProvider;

    public AbpLanguagesController(
        IAbpRequestCultureResolver cultureResolver,
        IOptions<AbpAspNetLocalizationOptions> localizationOptions,
        ILanguageProvider languageProvider)
    {
        _cultureResolver = Check.NotNull(cultureResolver, nameof(cultureResolver));
        _localizationOptions = Check.NotNull(localizationOptions, nameof(localizationOptions)).Value;
        _languageProvider = Check.NotNull(languageProvider, nameof(languageProvider));
    }

    [HttpGet]
    public virtual async Task<ActionResult> Switch(
        string? culture,
        string? uiCulture = null,
        string? returnUrl = null)
    {
        var resolvedCulture = await _cultureResolver.ResolveCultureAsync(culture, uiCulture: false);
        var resolvedUiCulture = string.IsNullOrWhiteSpace(uiCulture)
            ? await _cultureResolver.ResolveCultureAsync(culture, uiCulture: true)
            : await _cultureResolver.ResolveCultureAsync(uiCulture, uiCulture: true);
        resolvedUiCulture ??= resolvedCulture;

        if (resolvedCulture == null ||
            resolvedUiCulture == null)
        {
            throw new AbpValidationException(
                "The selected culture is not supported.",
                new[]
                {
                    new ValidationResult(
                        "The selected culture is not supported.",
                        new[]
                        {
                            resolvedCulture == null ? nameof(culture) : nameof(uiCulture)
                        }
                    )
                }
            );
        }

        AbpRequestCultureCookieHelper.SetCultureCookie(
            HttpContext,
            _localizationOptions.CultureName,
            resolvedCulture,
            resolvedUiCulture
        );

        var languages = await _languageProvider.GetLanguagesAsync();
        var target = AbpCultureReturnUrlHelper.ReplaceCulture(
            returnUrl,
            resolvedCulture.Name,
            resolvedUiCulture.Name,
            languages,
            GetCurrentCultureFromRequestCookie()
        );

        if (string.IsNullOrWhiteSpace(target) || !Url.IsLocalUrl(target))
        {
            return Redirect("~/");
        }

        return Redirect(target);
    }

    protected virtual string? GetCurrentCultureFromRequestCookie()
    {
        var aspNetCoreCookie = Request.Cookies[
            AbpRequestCultureCookieHelper.AspNetCoreCultureCookieName
        ]?.Value;
        if (AbpRequestCultureCookieHelper.TryParseAspNetCoreCookie(
                aspNetCoreCookie,
                out var cultureName,
                out _) &&
            !string.IsNullOrWhiteSpace(cultureName))
        {
            return cultureName;
        }

        var legacyCookie = Request.Cookies[_localizationOptions.CultureName]?.Value;
        if (string.IsNullOrWhiteSpace(legacyCookie))
        {
            return null;
        }

        var separatorIndex = legacyCookie!.IndexOf(';');
        return separatorIndex >= 0
            ? legacyCookie.Substring(0, separatorIndex).Trim()
            : legacyCookie.Trim();
    }
}
