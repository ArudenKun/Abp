using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityLinkUserRepository : IRepository<IdentityLinkUser, Guid>
{
    Task<IdentityLinkUser?> FindAsync(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityLinkUser>> GetListAsync(
        IdentityLinkUserInfo source,
        List<IdentityLinkUserInfo> targets,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityLinkUser>> GetListAsync(
        IdentityLinkUserInfo user,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityLinkUser>> GetListAsync(
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    );

    Task DeleteAsync(
        IdentityLinkUserInfo user,
        CancellationToken cancellationToken = default
    );
}
