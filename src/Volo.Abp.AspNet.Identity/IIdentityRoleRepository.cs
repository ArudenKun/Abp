using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityRoleRepository : IRepository<IdentityRole, Guid>
{
    Task<IdentityRole?> FindByNormalizedNameAsync(
        string normalizedName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityRole>> GetListAsync(
        string? sorting = null,
        int maxResultCount = int.MaxValue,
        int skipCount = 0,
        string? filter = null,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    );

    Task<long> GetCountAsync(
        string? filter = null,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityRole>> GetListByNamesAsync(
        IEnumerable<string> names,
        CancellationToken cancellationToken = default
    );

    Task<string?> FindRoleNameByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}
