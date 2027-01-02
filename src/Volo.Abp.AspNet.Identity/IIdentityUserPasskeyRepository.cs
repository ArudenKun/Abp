using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityUserPasskeyRepository : IRepository<IdentityUserPasskey>
{
    Task<IdentityUserPasskey?> FindByCredentialIdAsync(
        byte[] credentialId,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUserPasskey>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task DeleteAsync(
        Guid userId,
        byte[] credentialId,
        CancellationToken cancellationToken = default
    );

    Task DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default);
}
