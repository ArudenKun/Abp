using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserPasswordHistoryManager : ITransientDependency
{
    protected IIdentityUserPasswordHistoryRepository PasswordHistoryRepository { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityUserPasswordHistoryManager(
        IIdentityUserPasswordHistoryRepository passwordHistoryRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        PasswordHistoryRepository = Check.NotNull(
            passwordHistoryRepository,
            nameof(passwordHistoryRepository)
        );
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task AddAsync(
        Guid userId,
        string passwordHash,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Check.NotNullOrWhiteSpace(passwordHash, nameof(passwordHash));

        if (await PasswordHistoryRepository.IsPasswordUsedBeforeAsync(
                userId,
                passwordHash,
                cancellationToken
            ))
        {
            return;
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await PasswordHistoryRepository.InsertAsync(
                new IdentityUserPasswordHistory(userId, passwordHash, tenantId)
            );
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual Task<List<IdentityUserPasswordHistory>> GetListAsync(
        Guid userId,
        int maxResultCount = 100,
        CancellationToken cancellationToken = default
    )
    {
        return PasswordHistoryRepository.GetListAsync(userId, maxResultCount, cancellationToken);
    }

    public virtual Task<bool> IsPasswordUsedBeforeAsync(
        Guid userId,
        string passwordHash,
        CancellationToken cancellationToken = default
    )
    {
        return PasswordHistoryRepository.IsPasswordUsedBeforeAsync(
            userId,
            passwordHash,
            cancellationToken
        );
    }
}
