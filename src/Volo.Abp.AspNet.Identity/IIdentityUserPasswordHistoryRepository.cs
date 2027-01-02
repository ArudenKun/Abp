using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityUserPasswordHistoryRepository : IRepository<IdentityUserPasswordHistory>
{
    Task<List<IdentityUserPasswordHistory>> GetListAsync(
        Guid userId,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    );

    Task<bool> IsPasswordUsedBeforeAsync(
        Guid userId,
        string passwordHash,
        CancellationToken cancellationToken = default
    );
}
