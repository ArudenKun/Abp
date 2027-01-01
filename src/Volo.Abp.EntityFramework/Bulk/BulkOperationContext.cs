using System;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;

namespace Volo.Abp.EntityFramework;

internal sealed class BulkOperationContext : IDisposable
{
    private readonly DbContextTransaction? _ownedTransaction;
    private readonly bool _closeConnection;
    private bool _completed;

    public DbContext Context { get; }

    public SqlConnection SqlConnection { get; }

    public DbTransaction? Transaction { get; }

    public int? CommandTimeout { get; }

    private BulkOperationContext(
        DbContext context,
        SqlConnection sqlConnection,
        DbContextTransaction? ownedTransaction,
        DbTransaction? transaction,
        bool closeConnection,
        int? commandTimeout)
    {
        Context = context;
        SqlConnection = sqlConnection;
        _ownedTransaction = ownedTransaction;
        Transaction = transaction;
        _closeConnection = closeConnection;
        CommandTimeout = commandTimeout;
    }

    public static async Task<BulkOperationContext> CreateAsync(
        DbContext context,
        bool useTransaction,
        int? commandTimeout,
        CancellationToken cancellationToken)
    {
        Check.NotNull(context, nameof(context));

        var connection = context.Database.Connection;
        if (!(connection is SqlConnection sqlConnection))
        {
            throw new NotSupportedException(
                $"Bulk operations require a SQL Server System.Data.SqlClient.SqlConnection, but the current connection is '{connection.GetType().FullName}'."
            );
        }

        var closeConnection = false;
        try
        {
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                closeConnection = true;
            }

            DbContextTransaction? ownedTransaction = null;
            var currentTransaction = context.Database.CurrentTransaction;
            if (currentTransaction == null &&
                useTransaction &&
                System.Transactions.Transaction.Current == null)
            {
                ownedTransaction = context.Database.BeginTransaction();
            }

            var effectiveTransaction = ownedTransaction ?? currentTransaction;
            return new BulkOperationContext(
                context,
                sqlConnection,
                ownedTransaction,
                effectiveTransaction?.UnderlyingTransaction,
                closeConnection,
                commandTimeout
            );
        }
        catch
        {
            if (closeConnection && sqlConnection.State != ConnectionState.Closed)
            {
                sqlConnection.Close();
            }

            throw;
        }
    }

    public void Commit()
    {
        if (_ownedTransaction != null && !_completed)
        {
            _ownedTransaction.Commit();
            _completed = true;
        }
    }

    public void Rollback()
    {
        if (_ownedTransaction != null && !_completed)
        {
            try
            {
                _ownedTransaction.Rollback();
            }
            finally
            {
                _completed = true;
            }
        }
    }

    public void Dispose()
    {
        if (_ownedTransaction != null)
        {
            if (!_completed)
            {
                try
                {
                    _ownedTransaction.Rollback();
                }
                catch
                {
                    // Ignore rollback failures while disposing after an earlier failure.
                }
            }

            _ownedTransaction.Dispose();
        }

        if (_closeConnection && SqlConnection.State != ConnectionState.Closed)
        {
            SqlConnection.Close();
        }
    }
}
