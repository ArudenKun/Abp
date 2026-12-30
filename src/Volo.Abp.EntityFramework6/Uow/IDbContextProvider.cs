using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;

namespace Volo.Abp.EntityFramework6.Uow;

/// <summary>
/// Provides the <typeparamref name="TDbContext"/> associated with the current ABP Unit of Work.
/// </summary>
public interface IDbContextProvider<TDbContext>
    where TDbContext : DbContext
{
    Task<TDbContext> GetDbContextAsync(CancellationToken cancellationToken = default);
}
