using Volo.Abp.Settings;

namespace Abp.AspNet.SampleApp;

public class SampleAppSettingDefinitionProvider : SettingDefinitionProvider
{
    public const string WelcomeMessage = "SampleApp.WelcomeMessage";
    public const string MaxBookCount = "SampleApp.MaxBookCount";
    public const string EnableNotifications = "SampleApp.EnableNotifications";

    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(new SettingDefinition(
            WelcomeMessage,
            "Welcome to the SampleApp JavaScript API demo!",
            isVisibleToClients: true
        ));

        context.Add(new SettingDefinition(
            MaxBookCount,
            "100",
            isVisibleToClients: true
        ));

        context.Add(new SettingDefinition(
            EnableNotifications,
            "true",
            isVisibleToClients: true
        ));
    }
}
