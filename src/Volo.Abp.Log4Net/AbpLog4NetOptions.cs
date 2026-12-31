namespace Volo.Abp.Log4Net;

/// <summary>
/// Options for configuring log4net integration.
/// </summary>
public class AbpLog4NetOptions
{
    /// <summary>
    /// Path to the log4net XML configuration file. Relative paths are resolved against
    /// the application base directory and current directory.
    /// Default: "log4net.config".
    /// </summary>
    public string ConfigFile { get; set; } = "log4net.config";

    /// <summary>
    /// Enables watching the configuration file for changes.
    /// Default: false (same as legacy Abp.Castle.Log4Net).
    /// </summary>
    public bool ReloadOnChange { get; set; }

    /// <summary>
    /// Name of the log4net repository created/configured by this provider.
    /// Default: "AbpLog4Net".
    /// </summary>
    public string RepositoryName { get; set; } = "AbpLog4Net";

    /// <summary>
    /// Falls back to the log4net section of App.config/Web.config when the configured
    /// configuration file does not exist.
    /// Default: true.
    /// </summary>
    public bool ConfigureFromAppConfig { get; set; } = true;

    /// <summary>
    /// Throws a FileNotFoundException when the configured log4net config file does not
    /// exist instead of falling back to App.config/Web.config.
    /// Default: false.
    /// </summary>
    public bool ThrowIfConfigFileNotFound { get; set; }
}
