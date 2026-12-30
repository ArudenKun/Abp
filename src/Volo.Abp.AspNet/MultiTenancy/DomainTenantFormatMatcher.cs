using System;
using System.Text;
using System.Text.RegularExpressions;

namespace Volo.Abp.AspNet.MultiTenancy;

/// <summary>
/// Matches a host name against legacy ABP domain formats such as <c>{0}.example.com</c> or
/// <c>{TENANT}.example.com</c> and extracts the first dynamic part as the tenant name.
/// </summary>
public static class DomainTenantFormatMatcher
{
    public static string? TryExtractTenantName(string? domainFormat, string? hostName)
    {
        if (string.IsNullOrWhiteSpace(domainFormat) || string.IsNullOrWhiteSpace(hostName))
        {
            return null;
        }

        var host = hostName!.Trim().TrimEnd('.');

        foreach (var rawFormat in domainFormat!.Split(';'))
        {
            var format = NormalizeFormat(rawFormat);
            if (format == null || format.IndexOf('{') < 0)
            {
                continue;
            }

            var pattern = "^" + BuildRegexPattern(format) + "$";
            var match = Regex.Match(host, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (match.Success && match.Groups["tenant"].Success)
            {
                var tenantName = match.Groups["tenant"].Value;
                if (!string.IsNullOrWhiteSpace(tenantName) &&
                    !string.Equals(tenantName, "www", StringComparison.OrdinalIgnoreCase))
                {
                    return tenantName;
                }
            }
        }

        return null;
    }

    private static string? NormalizeFormat(string rawFormat)
    {
        var format = rawFormat.Trim();
        if (format.Length == 0)
        {
            return null;
        }

        if (format.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
        {
            format = format.Substring("http://".Length);
        }
        else if (format.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            format = format.Substring("https://".Length);
        }

        var portIndex = format.IndexOf(':');
        if (portIndex >= 0)
        {
            format = format.Substring(0, portIndex);
        }

        format = format.TrimEnd('/');
        return format.Length == 0 ? null : format;
    }

    private static string BuildRegexPattern(string format)
    {
        var pattern = new StringBuilder();
        var firstDynamicPart = true;

        for (var i = 0; i < format.Length; i++)
        {
            if (format[i] == '{')
            {
                var closingIndex = format.IndexOf('}', i + 1);
                if (closingIndex > i + 1)
                {
                    // Match legacy FormattedStringValueExtracter behavior: the dynamic part is
                    // whatever appears before the next literal part of the format.
                    pattern.Append(firstDynamicPart ? "(?<tenant>.*?)" : ".*?");
                    firstDynamicPart = false;
                    i = closingIndex;
                    continue;
                }
            }

            pattern.Append(Regex.Escape(format[i].ToString()));
        }

        return pattern.ToString();
    }
}
