using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserDelegationManager : ITransientDependency
{
    protected IIdentityUserDelegationRepository DelegationRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityUserDelegationManager(
        IIdentityUserDelegationRepository delegationRepository,
        IGuidGenerator guidGenerator,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        DelegationRepository = Check.NotNull(
            delegationRepository,
            nameof(delegationRepository)
        );
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        CurrentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task DelegateNewUserAsync(
        Guid sourceUserId,
        Guid targetUserId,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotDefaultOrNull<Guid>(sourceUserId, nameof(sourceUserId));
        Check.NotDefaultOrNull<Guid>(targetUserId, nameof(targetUserId));

        if (sourceUserId == targetUserId)
        {
            throw new UserFriendlyException("A user can not delegate to itself.");
        }

        if (endTime <= startTime)
        {
            throw new UserFriendlyException("End time must be greater than start time.");
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await DelegationRepository.InsertAsync(
                new IdentityUserDelegation(
                    GuidGenerator.Create(),
                    sourceUserId,
                    targetUserId,
                    startTime,
                    endTime,
                    CurrentTenant.Id
                )
            );
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteDelegationAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var delegation = await DelegationRepository.FindAsync(id);
            if (delegation == null)
            {
                return;
            }

            if (delegation.SourceUserId != userId)
            {
                throw new UserFriendlyException("You can not delete this delegation.");
            }

            await DelegationRepository.DeleteAsync(delegation);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<IdentityUserDelegation?> FindActiveDelegationByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return DelegationRepository.FindActiveDelegationByIdAsync(id, cancellationToken);
    }

    public virtual Task<List<IdentityUserDelegation>> GetActiveDelegationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        return DelegationRepository.GetActiveDelegationsAsync(userId, cancellationToken);
    }

    public virtual Task<List<IdentityUserDelegation>> GetListAsync(
        Guid? sourceUserId = null,
        Guid? targetUserId = null,
        CancellationToken cancellationToken = default
    )
    {
        return DelegationRepository.GetListAsync(sourceUserId, targetUserId, cancellationToken);
    }
}
