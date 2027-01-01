namespace Volo.Abp.AspNet.Mvc.UI.Theming;

public interface ITheme
{
    string Name { get; }

    string GetLayoutPath(string layoutName);
}

public abstract class ThemeBase : ITheme
{
    public abstract string Name { get; }

    public abstract string GetLayoutPath(string layoutName);
}

public class BasicTheme : ThemeBase
{
    public const string ThemeName = "basic";

    public override string Name => ThemeName;

    public virtual string BasePath => "~/Views/Themes/Basic";

    public override string GetLayoutPath(string layoutName)
    {
        return BasePath.TrimEnd('/') + "/" + layoutName + ".cshtml";
    }
}

public class AdminLteTheme : ThemeBase
{
    public const string ThemeName = "adminlte";

    public override string Name => ThemeName;

    public virtual string BasePath => "~/Views/Themes/AdminLte";

    public override string GetLayoutPath(string layoutName)
    {
        return BasePath.TrimEnd('/') + "/" + layoutName + ".cshtml";
    }
}
