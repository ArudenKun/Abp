using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.EntityFramework6.Uow;

/// <summary>
/// Resolves <typeparamref name="TDbContext"/> within the active <see cref="IUnitOfWork"/>,
/// attaching a <see cref="Ef6DatabaseApi{TDbContext}"/> and <see cref="Ef6TransactionApi"/>.
/// </summary>
public class UnitOfWorkDbContextProvider<TDbContext> : IDbContextProvider<TDbContext>
    where TDbContext : DbContext
{
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public UnitOfWorkDbContextProvider(IUnitOfWorkManager unitOfWorkManager)
    {
        _unitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual Task<TDbContext> GetDbContextAsync(CancellationToken cancellationToken = default)
    {
        var unitOfWork = _unitOfWorkManager.Current;
        if (unitOfWork == null)
        {
            throw new AbpException(
                $"A DbContext can only be created inside a unit of work! Could not find an active unit of work for '{typeof(TDbContext).FullName}'."
            );
        }

        var databaseApiKey = $"Ef6_{typeof(TDbContext).FullName}";
        var databaseApi = unitOfWork.FindDatabaseApi(databaseApiKey) as Ef6DatabaseApi<TDbContext>;

        if (databaseApi == null)
        {
            var dbContext = unitOfWork.ServiceProvider.GetRequiredService<TDbContext>();
            if (dbContext is AbpDbContext<TDbContext> abpDbContext &&
                abpDbContext.LazyServiceProvider == null)
            {
                abpDbContext.LazyServiceProvider = new AbpLazyServiceProvider(unitOfWork.ServiceProvider);
            }

            databaseApi = new Ef6DatabaseApi<TDbContext>(dbContext);
            unitOfWork.AddDatabaseApi(databaseApiKey, databaseApi);

            if (unitOfWork.Options.IsTransactional)
            {
                var transactionApiKey = $"Ef6Tx_{typeof(TDbContext).FullName}";
                var transaction = unitOfWork.Options.IsolationLevel.HasValue
                    ? dbContext.Database.BeginTransaction(unitOfWork.Options.IsolationLevel.Value)
                    : dbContext.Database.BeginTransaction();

                unitOfWork.AddTransactionApi(transactionApiKey, new Ef6TransactionApi(transaction));
            }
        }

        return Task.FromResult(databaseApi.DbContext);
    }
}
