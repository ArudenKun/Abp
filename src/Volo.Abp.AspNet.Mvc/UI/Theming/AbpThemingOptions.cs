using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Options;
using Volo.Abp;

namespace Volo.Abp.AspNet.Mvc.UI.Theming;

public class AbpThemingOptions
{
    public string? DefaultThemeName { get; set; }

    public List<ITheme> Themes { get; } = new List<ITheme>();

    public virtual AbpThemingOptions AddTheme(ITheme theme)
    {
        Check.NotNull(theme, nameof(theme));

        Themes.RemoveAll(existing =>
            string.Equals(existing.Name, theme.Name, StringComparison.OrdinalIgnoreCase)
        );
        Themes.Add(theme);
        return this;
    }

    public virtual ITheme? GetThemeOrNull(string? themeName)
    {
        if (string.IsNullOrWhiteSpace(themeName))
        {
            return null;
        }

        return Themes.LastOrDefault(theme =>
            string.Equals(theme.Name, themeName, StringComparison.OrdinalIgnoreCase)
        );
    }

    public virtual ITheme GetTheme(string themeName)
    {
        Check.NotNullOrWhiteSpace(themeName, nameof(themeName));

        var theme = GetThemeOrNull(themeName);
        if (theme == null)
        {
            throw new AbpException($"Theme '{themeName}' was not found.");
        }

        return theme;
    }
}

public class ThemeSelectionContext
{
    public IServiceProvider ServiceProvider { get; }

    public ThemeSelectionContext(IServiceProvider serviceProvider)
    {
        ServiceProvider = serviceProvider;
    }
}

public interface IThemeSelector
{
    ITheme SelectTheme(ThemeSelectionContext context);
}

public class DefaultThemeSelector : IThemeSelector
{
    protected AbpThemingOptions Options { get; }

    public DefaultThemeSelector(IOptions<AbpThemingOptions> options)
    {
        Options = options.Value;
    }

    public virtual ITheme SelectTheme(ThemeSelectionContext context)
    {
        var theme = Options.GetThemeOrNull(Options.DefaultThemeName) ??
                    Options.Themes.FirstOrDefault();

        if (theme == null)
        {
            throw new AbpException(
                "No UI theme has been configured. Configure AbpThemingOptions and add at least one theme."
            );
        }

        return theme;
    }
}

public interface IThemeManager
{
    ITheme CurrentTheme { get; }

    ITheme GetTheme(string themeName);

    bool TryGetTheme(string themeName, out ITheme? theme);
}

public class ThemeManager : IThemeManager
{
    protected AbpThemingOptions Options { get; }
    protected IThemeSelector ThemeSelector { get; }
    protected IServiceProvider ServiceProvider { get; }

    public ThemeManager(
        IOptions<AbpThemingOptions> options,
        IThemeSelector themeSelector,
        IServiceProvider serviceProvider)
    {
        Options = options.Value;
        ThemeSelector = themeSelector;
        ServiceProvider = serviceProvider;
    }

    public virtual ITheme CurrentTheme =>
        ThemeSelector.SelectTheme(new ThemeSelectionContext(ServiceProvider));

    public virtual ITheme GetTheme(string themeName)
    {
        return Options.GetTheme(themeName);
    }

    public virtual bool TryGetTheme(string themeName, out ITheme? theme)
    {
        theme = Options.GetThemeOrNull(themeName);
        return theme != null;
    }
}
