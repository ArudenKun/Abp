using System;
using System.Collections.Generic;
using System.Globalization;

namespace Volo.Abp.AspNet.Mvc.UI.Theme.Shared;

/// <summary>
/// Maps HTTP status codes to custom MVC error views, mirroring modern ABP's
/// <c>AbpErrorPageOptions</c>.
/// </summary>
public class AbpErrorPageOptions
{
    public IDictionary<string, string> ErrorViewUrls { get; }

    public AbpErrorPageOptions()
    {
        ErrorViewUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public virtual string? GetErrorViewUrl(int statusCode)
    {
        var key = statusCode.ToString(CultureInfo.InvariantCulture);
        if (ErrorViewUrls.TryGetValue(key, out var viewUrl) &&
            !string.IsNullOrWhiteSpace(viewUrl))
        {
            return viewUrl;
        }

        return null;
    }
}
