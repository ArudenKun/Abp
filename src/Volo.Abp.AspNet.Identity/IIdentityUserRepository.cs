using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.Identity;

public interface IIdentityUserRepository : IRepository<IdentityUser, Guid>
{
    Task<IdentityUser?> FindByNormalizedUserNameAsync(
        string normalizedUserName,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    );

    Task<IdentityUser?> FindByNormalizedEmailAsync(
        string normalizedEmail,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    );

    Task<IdentityUser?> FindByUserNameOrEmailAsync(
        string normalizedUserNameOrEmail,
        bool includeDetails = true,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUser>> GetListAsync(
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

    Task<List<IdentityRole>> GetRolesAsync(
        Guid id,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    );

    Task<List<IdentityUser>> GetUsersInRoleAsync(
        string roleName,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    );

    Task<string?> FindUserNameByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    );
}
