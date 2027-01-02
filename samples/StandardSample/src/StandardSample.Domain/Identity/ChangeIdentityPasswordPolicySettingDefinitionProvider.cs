using Volo.Abp.Settings;

namespace StandardSample.Identity;

public class ChangeIdentityPasswordPolicySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        SetDefault(context, "Abp.Identity.Password.RequireNonAlphanumeric");
        SetDefault(context, "Abp.Identity.Password.RequireLowercase");
        SetDefault(context, "Abp.Identity.Password.RequireUppercase");
        SetDefault(context, "Abp.Identity.Password.RequireDigit");
    }

    private static void SetDefault(ISettingDefinitionContext context, string name)
    {
        var definition = context.GetOrNull(name);
        if (definition != null)
        {
            definition.DefaultValue = false.ToString();
        }
    }
}
