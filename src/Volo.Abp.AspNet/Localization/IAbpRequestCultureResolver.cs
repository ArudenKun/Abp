using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Localization;

/// <summary>
/// Resolves the culture for an OWIN request from the request, the modern ABP supported languages
/// and the <c>Abp.Localization.DefaultLanguage</c> setting.
/// </summary>
public interface IAbpRequestCultureResolver
{
    Task<AbpRequestCultureResult> ResolveAsync(IOwinContext context);

    Task<CultureInfo?> ResolveCultureAsync(string? name, bool uiCulture = false);
}
