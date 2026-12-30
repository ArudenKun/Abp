namespace Volo.Abp.AspNet.Localization;

/// <summary>
/// Describes which source produced the resolved request culture.
/// </summary>
public enum AbpRequestCultureSource
{
    QueryString,
    Header,
    Cookie,
    BrowserLanguage,
    DefaultLanguageSetting,
    Fallback
}
