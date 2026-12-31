using Newtonsoft.Json.Serialization;

namespace Volo.Abp.AspNet.Json;

/// <summary>
/// Camel-cases object property names while preserving dictionary keys, matching modern ABP's
/// JSON contract resolver behavior for metadata and ExtraProperties dictionaries.
/// </summary>
public class AbpJsonCamelCaseContractResolver : CamelCasePropertyNamesContractResolver
{
    public AbpJsonCamelCaseContractResolver()
    {
        NamingStrategy = new CamelCaseNamingStrategy
        {
            ProcessDictionaryKeys = false,
            OverrideSpecifiedNames = true
        };
    }
}
