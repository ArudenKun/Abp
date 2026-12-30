using System;
using System.Globalization;

namespace Volo.Abp.AspNet.Localization;

/// <summary>
/// Resolved culture and UI culture for the current request.
/// </summary>
public class AbpRequestCultureResult
{
    public CultureInfo Culture { get; }

    public CultureInfo UICulture { get; }

    public AbpRequestCultureSource Source { get; }

    public AbpRequestCultureResult(CultureInfo culture, CultureInfo uiCulture, AbpRequestCultureSource source)
    {
        Culture = culture ?? throw new ArgumentNullException(nameof(culture));
        UICulture = uiCulture ?? throw new ArgumentNullException(nameof(uiCulture));
        Source = source;
    }
}
