using Volo.Abp.Settings;

namespace TemplateApp.Settings;

public class TemplatePrefixSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(TemplatePrefixSettings.MySetting1));
    }
}
