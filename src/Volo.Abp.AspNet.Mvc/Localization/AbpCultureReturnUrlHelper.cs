using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Volo.Abp.Localization;

namespace Volo.Abp.AspNet.Mvc.Localization;

/// <summary>
/// Replaces the culture segment or culture query parameters in a return URL when switching languages.
/// </summary>
public static class AbpCultureReturnUrlHelper
{
    public static string ReplaceCulture(
        string? returnUrl,
        string culture,
        string uiCulture,
        IEnumerable<LanguageInfo>? supportedLanguages = null,
        string? currentCulture = null)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "~/";
        }

        var value = returnUrl!.Trim();
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("//", StringComparison.Ordinal))
        {
            return value;
        }

        if (value.StartsWith("~/", StringComparison.Ordinal))
        {
            value = value.Substring(1);
        }

        var fragment = string.Empty;
        var hashIndex = value.IndexOf('#');
        if (hashIndex >= 0)
        {
            fragment = value.Substring(hashIndex);
            value = value.Substring(0, hashIndex);
        }

        var query = string.Empty;
        var queryIndex = value.IndexOf('?');
        if (queryIndex >= 0)
        {
            query = value.Substring(queryIndex + 1);
            value = value.Substring(0, queryIndex);
        }

        if (!string.IsNullOrEmpty(query))
        {
            var queryCollection = HttpUtility.ParseQueryString(query);
            var hasCultureQuery = queryCollection.AllKeys.Any(key =>
                string.Equals(key, "culture", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(key, "ui-culture", StringComparison.OrdinalIgnoreCase)
            );

            if (hasCultureQuery)
            {
                queryCollection["culture"] = culture;
                queryCollection["ui-culture"] = uiCulture;
                query = queryCollection.ToString();
            }
        }

        var path = EnsureLeadingSlash(value);
        var segments = path.Split('/');
        var languages = supportedLanguages?.ToList() ?? new List<LanguageInfo>();
        var replaced = false;

        if (!string.IsNullOrWhiteSpace(currentCulture))
        {
            for (var i = 1; i < segments.Length; i++)
            {
                if (string.Equals(
                        segments[i],
                        currentCulture!.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    segments[i] = culture;
                    replaced = true;
                    break;
                }
            }
        }

        if (!replaced)
        {
            for (var i = 1; i < segments.Length; i++)
            {
                if (segments[i].Length == 0)
                {
                    continue;
                }

                if (IsSupportedCulture(segments[i], culture, uiCulture, languages))
                {
                    segments[i] = culture;
                    break;
                }
            }
        }

        return string.Join("/", segments) +
               (string.IsNullOrEmpty(query) ? string.Empty : "?" + query) +
               fragment;
    }

    private static string EnsureLeadingSlash(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return "/";
        }

        return path.StartsWith("/", StringComparison.Ordinal) ? path : "/" + path;
    }

    private static bool IsSupportedCulture(
        string segment,
        string culture,
        string uiCulture,
        IReadOnlyList<LanguageInfo> languages)
    {
        if (string.Equals(segment, culture, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(segment, uiCulture, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return languages.Any(language =>
            string.Equals(language.CultureName, segment, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(language.UiCultureName, segment, StringComparison.OrdinalIgnoreCase)
        );
    }
}
