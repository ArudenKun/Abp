using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityUserTokenRepository : IRepository<IdentityUserToken>
{
    Task<IdentityUserToken?> FindAsync(
        Guid userId,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUserToken>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );
}
