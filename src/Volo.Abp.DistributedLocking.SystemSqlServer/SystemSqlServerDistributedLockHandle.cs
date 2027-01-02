using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using Medallion.Threading;

namespace Volo.Abp.DistributedLocking.SystemSqlServer;

public sealed class SystemSqlServerDistributedLockHandle : IDistributedSynchronizationHandle
{
    private readonly string _resourceName;
    private readonly CancellationTokenSource _handleLostTokenSource = new();
    private readonly CancellationToken _handleLostToken;
    private int _disposed;

    internal SqlConnection Connection { get; }

    internal SystemSqlServerDistributedLockHandle(SqlConnection connection, string resourceName)
    {
        Connection = connection;
        _resourceName = resourceName;
        _handleLostToken = _handleLostTokenSource.Token;
        Connection.StateChange += OnConnectionStateChange;
    }

    public CancellationToken HandleLostToken
    {
        get
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                throw new ObjectDisposedException(nameof(SystemSqlServerDistributedLockHandle));
            }

            return _handleLostToken;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Connection.StateChange -= OnConnectionStateChange;
        try
        {
            SystemSqlServerDistributedLock.TryRelease(Connection, _resourceName);
        }
        finally
        {
            Connection.Dispose();
            CancelHandleLostToken();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Connection.StateChange -= OnConnectionStateChange;
        try
        {
            await SystemSqlServerDistributedLock.TryReleaseAsync(Connection, _resourceName)
                .ConfigureAwait(false);
        }
        finally
        {
            Connection.Dispose();
            CancelHandleLostToken();
        }
    }

    private void OnConnectionStateChange(object sender, StateChangeEventArgs e)
    {
        if (e.CurrentState != ConnectionState.Open && Volatile.Read(ref _disposed) == 0)
        {
            CancelHandleLostToken();
        }
    }

    private void CancelHandleLostToken()
    {
        try
        {
            if (!_handleLostTokenSource.IsCancellationRequested)
            {
                _handleLostTokenSource.Cancel();
            }
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
