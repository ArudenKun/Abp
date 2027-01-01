using System.Collections.Generic;

namespace Volo.Abp.AspNet.Bundling;

public class BundleParameterDictionary : Dictionary<string, string>
{
    public const string InteractiveAutoPropertyName = "InteractiveAuto";

    public bool InteractiveAuto
    {
        get => TryGetValue(InteractiveAutoPropertyName, out var value) && bool.TryParse(value, out var result) && result;
        set => this[InteractiveAutoPropertyName] = value.ToString();
    }
}
