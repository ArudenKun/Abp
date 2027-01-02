using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityLinkUserManager : ITransientDependency
{
    protected IIdentityLinkUserRepository LinkUserRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityLinkUserManager(
        IIdentityLinkUserRepository linkUserRepository,
        IGuidGenerator guidGenerator,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        LinkUserRepository = Check.NotNull(linkUserRepository, nameof(linkUserRepository));
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task LinkAsync(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(source, nameof(source));
        Check.NotNull(target, nameof(target));

        if (IsSameUser(source, target))
        {
            throw new UserFriendlyException("A user can not be linked to itself.");
        }

        var existing = await LinkUserRepository.FindAsync(source, target, cancellationToken);
        if (existing != null)
        {
            return;
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await LinkUserRepository.InsertAsync(
                new IdentityLinkUser(GuidGenerator.Create(), source, target)
            );
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task UnlinkAsync(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(source, nameof(source));
        Check.NotNull(target, nameof(target));

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var existing = await LinkUserRepository.FindAsync(source, target, cancellationToken);
            if (existing == null)
            {
                return;
            }

            await LinkUserRepository.DeleteAsync(existing);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task<bool> IsLinkedAsync(
        IdentityLinkUserInfo source,
        IdentityLinkUserInfo target,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(source, nameof(source));
        Check.NotNull(target, nameof(target));

        if (IsSameUser(source, target))
        {
            return false;
        }

        return await LinkUserRepository.FindAsync(source, target, cancellationToken) != null;
    }

    public virtual async Task<List<IdentityLinkUser>> GetListAsync(
        IdentityLinkUserInfo user,
        bool includeDetails = false,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotNull(user, nameof(user));
        var list = await LinkUserRepository.GetListAsync(user, cancellationToken);
        return list.Take(maxResultCount).ToList();
    }

    public virtual async Task<List<IdentityLinkUser>> GetListAsync(
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    )
    {
        return await LinkUserRepository.GetListAsync(maxResultCount, cancellationToken);
    }

    protected virtual bool IsSameUser(IdentityLinkUserInfo source, IdentityLinkUserInfo target)
    {
        return source.UserId == target.UserId && source.TenantId == target.TenantId;
    }
}
