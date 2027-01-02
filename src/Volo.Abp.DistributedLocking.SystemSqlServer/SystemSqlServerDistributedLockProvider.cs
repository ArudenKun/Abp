using System;
using Medallion.Threading;
using Volo.Abp;

namespace Volo.Abp.DistributedLocking.SystemSqlServer;

/// <summary>
/// Creates SQL Server application locks using built-in <see cref="System.Data.SqlClient"/>.
/// </summary>
public class SystemSqlServerDistributedLockProvider : IDistributedLockProvider
{
    public string ConnectionString { get; }

    public SystemSqlServerDistributedLockProvider(string connectionString)
    {
        ConnectionString = Check.NotNullOrWhiteSpace(connectionString, nameof(connectionString));
    }

    public IDistributedLock CreateLock(string name)
    {
        return new SystemSqlServerDistributedLock(name, ConnectionString);
    }
}
