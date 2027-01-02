using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Medallion.Threading;
using Volo.Abp;

namespace Volo.Abp.DistributedLocking.SystemSqlServer;

internal sealed class SystemSqlServerDistributedLock : IDistributedLock
{
    public const int MaxResourceNameLength = 255;

    public string Name { get; }

    private readonly string _connectionString;

    public SystemSqlServerDistributedLock(string name, string connectionString)
    {
        Name = NormalizeName(Check.NotNull(name, nameof(name)));
        _connectionString = Check.NotNullOrWhiteSpace(connectionString, nameof(connectionString));
    }

    public IDistributedSynchronizationHandle? TryAcquire(
        TimeSpan timeout = default,
        CancellationToken cancellationToken = default)
    {
        return TryAcquireAsync(timeout, cancellationToken).AsTask().GetAwaiter().GetResult();
    }

    public IDistributedSynchronizationHandle Acquire(
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var handle = TryAcquire(timeout ?? Timeout.InfiniteTimeSpan, cancellationToken);
        return handle ?? throw CreateTimeoutException();
    }

    public async ValueTask<IDistributedSynchronizationHandle?> TryAcquireAsync(
        TimeSpan timeout = default,
        CancellationToken cancellationToken = default)
    {
        return await TryAcquireInternalAsync(timeout, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<IDistributedSynchronizationHandle> AcquireAsync(
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var handle = await TryAcquireInternalAsync(
            timeout ?? Timeout.InfiniteTimeSpan,
            cancellationToken
        ).ConfigureAwait(false);

        return handle ?? throw CreateTimeoutException();
    }

    private async Task<IDistributedSynchronizationHandle?> TryAcquireInternalAsync(
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            var result = await ExecuteGetAppLockAsync(connection, Name, timeout, cancellationToken)
                .ConfigureAwait(false);

            if (result == 0 || result == 1)
            {
                return new SystemSqlServerDistributedLockHandle(connection, Name);
            }

            connection.Dispose();

            switch (result)
            {
                case -1:
                    return null;
                case -2:
                    throw new OperationCanceledException(
                        "The request for the SQL Server distributed lock was canceled."
                    );
                case -3:
                    throw new DeadlockException(
                        "The request for the SQL Server distributed lock failed due to a deadlock."
                    );
                case -999:
                    throw new ArgumentException(
                        "The request for the SQL Server distributed lock failed with exit code -999 " +
                        "(parameter validation or other error)."
                    );
                default:
                    if (result <= 0)
                    {
                        throw new InvalidOperationException(
                            $"The request for the SQL Server distributed lock failed with exit code {result}."
                        );
                    }

                    return null;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await TryReleaseAsync(connection, Name).ConfigureAwait(false);
            connection.Dispose();
            throw;
        }
        catch (SqlException exception) when (cancellationToken.IsCancellationRequested)
        {
            await TryReleaseAsync(connection, Name).ConfigureAwait(false);
            connection.Dispose();
            throw new OperationCanceledException(
                "The request for the SQL Server distributed lock was canceled.",
                exception,
                cancellationToken
            );
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static async Task<int> ExecuteGetAppLockAsync(
        SqlConnection connection,
        string resourceName,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var command = connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "sp_getapplock";
        command.Parameters.Add("@Resource", SqlDbType.NVarChar).Value = resourceName;
        command.Parameters.Add("@LockMode", SqlDbType.NVarChar).Value = "Exclusive";
        command.Parameters.Add("@LockOwner", SqlDbType.NVarChar).Value = "Session";
        command.Parameters.Add("@LockTimeout", SqlDbType.Int).Value = ToSqlTimeoutMilliseconds(timeout);
        command.Parameters.Add("@DbPrincipal", SqlDbType.NVarChar).Value = "public";

        var returnValue = command.Parameters.Add("@ReturnValue", SqlDbType.Int);
        returnValue.Direction = ParameterDirection.ReturnValue;

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        return (int)returnValue.Value;
    }

    internal static async Task TryReleaseAsync(SqlConnection connection, string resourceName)
    {
        try
        {
            if (connection.State != ConnectionState.Open)
            {
                return;
            }

            using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = "sp_releaseapplock";
            command.Parameters.Add("@Resource", SqlDbType.NVarChar).Value = resourceName;
            command.Parameters.Add("@LockOwner", SqlDbType.NVarChar).Value = "Session";

            await command.ExecuteNonQueryAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Closing the session also releases the session-owned application lock.
        }
    }

    internal static void TryRelease(SqlConnection connection, string resourceName)
    {
        try
        {
            if (connection.State != ConnectionState.Open)
            {
                return;
            }

            using var command = connection.CreateCommand();
            command.CommandType = CommandType.StoredProcedure;
            command.CommandText = "sp_releaseapplock";
            command.Parameters.Add("@Resource", SqlDbType.NVarChar).Value = resourceName;
            command.Parameters.Add("@LockOwner", SqlDbType.NVarChar).Value = "Session";
            command.ExecuteNonQuery();
        }
        catch
        {
            // Closing the session also releases the session-owned application lock.
        }
    }

    internal static int ToSqlTimeoutMilliseconds(TimeSpan timeout)
    {
        if (timeout == Timeout.InfiniteTimeSpan)
        {
            return -1;
        }

        if (timeout <= TimeSpan.Zero)
        {
            return 0;
        }

        var milliseconds = Math.Ceiling(timeout.TotalMilliseconds);
        return milliseconds >= int.MaxValue ? int.MaxValue : (int)milliseconds;
    }

    internal static string NormalizeName(string name)
    {
        if (name.Length <= MaxResourceNameLength)
        {
            return name;
        }

        using var sha = SHA512.Create();
        var hash = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(name)));
        if (hash.Length >= MaxResourceNameLength)
        {
            return hash.Substring(0, MaxResourceNameLength);
        }

        var prefix = name.Substring(0, MaxResourceNameLength - hash.Length);
        return prefix + hash;
    }

    private static TimeoutException CreateTimeoutException()
    {
        return new TimeoutException("Timeout exceeded when trying to acquire the distributed lock.");
    }
}
