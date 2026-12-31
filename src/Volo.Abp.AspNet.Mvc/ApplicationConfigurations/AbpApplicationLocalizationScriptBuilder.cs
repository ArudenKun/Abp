using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Volo.Abp.Json;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc.ApplicationConfigurations;

/// <summary>
/// Builds the client side ABP localization object and its JavaScript script.
/// </summary>
public class AbpApplicationLocalizationScriptBuilder
{
    private static readonly Dictionary<string, string> AbpUiStrings =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AreYouSure"] = "Are you sure?",
            ["AreYouSureYouWantToCancelEditingWarningMessage"] = "You have unsaved changes. Are you sure you want to close?",
            ["AreYouSureYouWantToDelete"] = "Are you sure you want to delete this item?",
            ["Cancel"] = "Cancel",
            ["Clear"] = "Clear",
            ["Close"] = "Close",
            ["Apply"] = "Apply",
            ["Today"] = "Today",
            ["Ok"] = "Ok",
            ["Yes"] = "Yes",
            ["No"] = "No",
            ["Save"] = "Save",
            ["Delete"] = "Delete",
            ["Edit"] = "Edit",
            ["Create"] = "Create",
            ["NewBook"] = "New book",
            ["Name"] = "Name",
            ["Type"] = "Type",
            ["PublishDate"] = "Publish Date",
            ["Price"] = "Price",
            ["Author"] = "Author",
            ["Search"] = "Search",
            ["Actions"] = "Actions",
            ["Error"] = "Error",
            ["Success"] = "Success",
            ["Warning"] = "Warning",
            ["Info"] = "Info",
            ["PagerInfo"] = "Showing _START_ to _END_ of _TOTAL_ entries",
            ["PagerInfoFiltered"] = "(filtered from _MAX_ total entries)",
            ["PagerInfoEmpty"] = "Showing 0 to 0 of 0 entries",
            ["PagerSearch"] = "Search:",
            ["ProcessingWithThreeDot"] = "Processing...",
            ["LoadingWithThreeDot"] = "Loading...",
            ["PagerShowMenuEntries"] = "Show _MENU_ entries",
            ["NoDataAvailableInDatatable"] = "No data available in table",
            ["PagerFirst"] = "First",
            ["PagerLast"] = "Last",
            ["PagerPrevious"] = "Previous",
            ["PagerNext"] = "Next",
            ["DatatableActionDropdownDefaultText"] = "Actions",
            ["EntityActionsDisabledTooltip"] = "No actions available",
            ["DefaultErrorMessage"] = "An error has occurred!",
            ["DefaultErrorMessageDetail"] = "Error detail not sent by server.",
            ["DefaultErrorMessage401"] = "You are not authenticated!",
            ["DefaultErrorMessage401Detail"] = "You should be authenticated (sign in) in order to perform this operation.",
            ["DefaultErrorMessage403"] = "You are not authorized!",
            ["DefaultErrorMessage403Detail"] = "You are not allowed to perform this operation.",
            ["DefaultErrorMessage404"] = "Resource not found!",
            ["DefaultErrorMessage404Detail"] = "The resource requested could not be found on the server."
        };

    protected AbpLocalizationOptions LocalizationOptions { get; }
    protected ILanguageProvider LanguageProvider { get; }
    protected IStringLocalizerFactory StringLocalizerFactory { get; }
    protected IJsonSerializer JsonSerializer { get; }

    public AbpApplicationLocalizationScriptBuilder(
        IOptions<AbpLocalizationOptions> localizationOptions,
        ILanguageProvider languageProvider,
        IStringLocalizerFactory stringLocalizerFactory,
        IJsonSerializer jsonSerializer)
    {
        LocalizationOptions = localizationOptions.Value;
        LanguageProvider = languageProvider;
        StringLocalizerFactory = stringLocalizerFactory;
        JsonSerializer = jsonSerializer;
    }

    public virtual async Task<AbpApplicationLocalizationDto> BuildAsync(string? cultureName = null)
    {
        var culture = ResolveCulture(cultureName);
        var languageInfos = await LanguageProvider.GetLanguagesAsync();

        var result = new AbpApplicationLocalizationDto
        {
            CultureName = culture.Name,
            CurrentCulture = new AbpCurrentCultureDto
            {
                Name = culture.Name,
                DisplayName = culture.DisplayName,
                EnglishName = culture.EnglishName,
                NativeName = culture.NativeName,
                CultureName = culture.TextInfo.CultureName,
                ThreeLetterIsoLanguageName = culture.ThreeLetterISOLanguageName,
                TwoLetterIsoLanguageName = culture.TwoLetterISOLanguageName,
                IsRightToLeft = culture.TextInfo.IsRightToLeft,
                DateTimeFormat = new AbpDateTimeFormatDto
                {
                    CalendarAlgorithmType = culture.DateTimeFormat.Calendar.AlgorithmType.ToString(),
                    DateTimeFormatLong = culture.DateTimeFormat.LongDatePattern,
                    ShortDatePattern = culture.DateTimeFormat.ShortDatePattern,
                    FullDateTimePattern = culture.DateTimeFormat.FullDateTimePattern,
                    DateSeparator = culture.DateTimeFormat.DateSeparator,
                    ShortTimePattern = culture.DateTimeFormat.ShortTimePattern,
                    LongTimePattern = culture.DateTimeFormat.LongTimePattern
                }
            },
            Languages = languageInfos
                .Select(language => new AbpLanguageDto
                {
                    CultureName = language.CultureName,
                    UiCultureName = language.UiCultureName,
                    DisplayName = language.DisplayName
                })
                .ToList(),
            DefaultResourceName = LocalizationOptions.DefaultResourceType != null
                ? LocalizationResourceNameAttribute.GetName(LocalizationOptions.DefaultResourceType)
                : null
        };

        result.Values["AbpUi"] = new Dictionary<string, string>(AbpUiStrings, StringComparer.Ordinal);

        foreach (var resource in LocalizationOptions.Resources.Values)
        {
            var resourceName = resource.ResourceName;
            if (string.IsNullOrWhiteSpace(resourceName))
            {
                continue;
            }

            try
            {
                // Ensure contributors are initialized before collecting all strings.
                StringLocalizerFactory.CreateByResourceNameOrNull(resourceName!);

                var localizedStrings = new Dictionary<string, LocalizedString>();
                foreach (var candidateCultureName in GetCultureCandidates(culture, languageInfos))
                {
                    var candidateStrings = new Dictionary<string, LocalizedString>();
                    await resource.Contributors.FillAsync(candidateCultureName, candidateStrings);
                    foreach (var pair in candidateStrings)
                    {
                        if (!localizedStrings.ContainsKey(pair.Key))
                        {
                            localizedStrings[pair.Key] = pair.Value;
                        }
                    }
                }

                var dictionary = localizedStrings.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value.Value,
                    StringComparer.Ordinal
                );

                if (result.Values.TryGetValue(resourceName!, out var existing))
                {
                    foreach (var pair in dictionary)
                    {
                        existing[pair.Key] = pair.Value;
                    }
                }
                else
                {
                    result.Values[resourceName!] = dictionary;
                }
            }
            catch
            {
                // A resource that cannot be enumerated should not break the whole script.
            }
        }

        return result;
    }

    public virtual string BuildScript(AbpApplicationLocalizationDto localization)
    {
        Check.NotNull(localization, nameof(localization));

        var languagesJson = JsonSerializer.Serialize(localization.Languages, camelCase: true);
        var currentCultureJson = JsonSerializer.Serialize(localization.CurrentCulture, camelCase: true);

        var script = new System.Text.StringBuilder();
        script.AppendLine("(function (abp) {");
        script.AppendLine("    abp.localization = abp.localization || {};");
        script.AppendLine("    abp.localization.languages = " + languagesJson + ";");
        script.AppendLine("    abp.localization.currentCulture = " + currentCultureJson + ";");
        script.AppendLine("    abp.localization.currentLanguage = " + currentCultureJson + ";");
        var defaultResourceNameJson = localization.DefaultResourceName == null
            ? "null"
            : JsonSerializer.Serialize(localization.DefaultResourceName);
        script.AppendLine(
            "    abp.localization.defaultResourceName = " + defaultResourceNameJson + ";"
        );
        script.AppendLine("    abp.localization.values = abp.localization.values || {};");

        foreach (var resource in localization.Values)
        {
            var nameJson = JsonSerializer.Serialize(resource.Key);
            var valuesJson = JsonSerializer.Serialize(resource.Value, camelCase: false)
                .Replace("<", "\\u003c");
            script.AppendLine("    abp.localization.values[" + nameJson + "] = " + valuesJson + ";");
        }

        script.AppendLine("})(window.abp = window.abp || {});");
        return script.ToString();
    }

    protected virtual List<string> GetCultureCandidates(CultureInfo culture, IReadOnlyList<LanguageInfo> languages)
    {
        var candidates = new List<string>();
        for (var current = culture; current != null && !string.IsNullOrEmpty(current.Name); current = current.Parent)
        {
            if (!candidates.Contains(current.Name, StringComparer.OrdinalIgnoreCase))
            {
                candidates.Add(current.Name);
            }
        }

        foreach (var language in languages)
        {
            if (!string.IsNullOrWhiteSpace(language.CultureName) &&
                !candidates.Contains(language.CultureName, StringComparer.OrdinalIgnoreCase))
            {
                candidates.Add(language.CultureName);
            }
        }

        return candidates;
    }

    protected virtual CultureInfo ResolveCulture(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return CultureInfo.CurrentUICulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(cultureName!);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.CurrentUICulture;
        }
    }
}
