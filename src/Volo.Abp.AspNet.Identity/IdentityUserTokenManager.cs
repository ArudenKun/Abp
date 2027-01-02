using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserTokenManager : ITransientDependency
{
    protected IIdentityUserTokenRepository TokenRepository { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityUserTokenManager(
        IIdentityUserTokenRepository tokenRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        TokenRepository = Check.NotNull(tokenRepository, nameof(tokenRepository));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual Task<IdentityUserToken?> FindAsync(
        Guid userId,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        return TokenRepository.FindAsync(userId, loginProvider, name, cancellationToken);
    }

    public virtual Task<List<IdentityUserToken>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        return TokenRepository.GetListAsync(userId, cancellationToken);
    }

    public virtual async Task<string?> GetValueAsync(
        Guid userId,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        return (await TokenRepository.FindAsync(userId, loginProvider, name, cancellationToken))?.Value;
    }

    public virtual async Task SetAsync(
        Guid userId,
        string loginProvider,
        string name,
        string? value,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var token = await TokenRepository.FindAsync(
                userId,
                loginProvider,
                name,
                cancellationToken
            );
            if (token == null)
            {
                await TokenRepository.InsertAsync(
                    new IdentityUserToken(userId, loginProvider, name, value, tenantId)
                );
            }
            else
            {
                token.Value = value;
                await TokenRepository.UpdateAsync(token);
            }

            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task RemoveAsync(
        Guid userId,
        string loginProvider,
        string name,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var token = await TokenRepository.FindAsync(
                userId,
                loginProvider,
                name,
                cancellationToken
            );
            if (token == null)
            {
                return;
            }

            await TokenRepository.DeleteAsync(token);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task RemoveAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await TokenRepository.DeleteAsync(x => x.UserId == userId);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }
}
