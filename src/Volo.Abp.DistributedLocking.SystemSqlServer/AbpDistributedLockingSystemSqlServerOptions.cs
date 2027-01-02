namespace Volo.Abp.DistributedLocking.SystemSqlServer;

/// <summary>
/// Options for the System.Data.SqlClient based SQL Server distributed lock provider.
/// </summary>
public class AbpDistributedLockingSystemSqlServerOptions
{
    /// <summary>
    /// Explicit SQL Server connection string. When empty, the connection string named by
    /// <see cref="ConnectionStringName"/> is read from <c>ConnectionStrings</c> configuration.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    /// Name of the connection string in the <c>ConnectionStrings</c> configuration section.
    /// </summary>
    public string ConnectionStringName { get; set; } = "Default";
}
