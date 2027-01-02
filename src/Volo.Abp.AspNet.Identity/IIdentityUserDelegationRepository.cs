using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityUserDelegationRepository : IRepository<IdentityUserDelegation, Guid>
{
    Task<IdentityUserDelegation?> FindActiveDelegationByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUserDelegation>> GetActiveDelegationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUserDelegation>> GetListAsync(
        Guid? sourceUserId = null,
        Guid? targetUserId = null,
        CancellationToken cancellationToken = default
    );
}
