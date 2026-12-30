using System.Globalization;
using System.Threading;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Workaround for the ASP.NET application startup culture problem, ported from legacy ABP.
/// </summary>
internal static class AbpThreadCultureSanitizer
{
    public static void Sanitize()
    {
        var currentCulture = CultureInfo.CurrentCulture;

        var invariantCulture = currentCulture;
        while (!invariantCulture.Equals(CultureInfo.InvariantCulture))
        {
            invariantCulture = invariantCulture.Parent;
        }

        if (ReferenceEquals(invariantCulture, CultureInfo.InvariantCulture))
        {
            return;
        }

        var thread = Thread.CurrentThread;
        thread.CurrentCulture = CultureInfo.GetCultureInfo(thread.CurrentCulture.Name);
        thread.CurrentUICulture = CultureInfo.GetCultureInfo(thread.CurrentUICulture.Name);
    }
}
