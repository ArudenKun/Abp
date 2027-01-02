using Volo.Abp.Settings;

namespace StandardSample.Settings;

public class StandardSampleSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(StandardSampleSettings.MySetting1));
    }
}
