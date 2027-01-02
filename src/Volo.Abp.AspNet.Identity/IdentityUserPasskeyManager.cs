using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityUserPasskeyManager : ITransientDependency
{
    protected IIdentityUserPasskeyRepository PasskeyRepository { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityUserPasskeyManager(
        IIdentityUserPasskeyRepository passkeyRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        PasskeyRepository = Check.NotNull(passkeyRepository, nameof(passkeyRepository));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual Task<IdentityUserPasskey?> FindByCredentialIdAsync(
        byte[] credentialId,
        CancellationToken cancellationToken = default
    )
    {
        return PasskeyRepository.FindByCredentialIdAsync(credentialId, cancellationToken);
    }

    public virtual Task<List<IdentityUserPasskey>> GetListAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        return PasskeyRepository.GetListAsync(userId, cancellationToken);
    }

    public virtual async Task<IdentityUserPasskey> AddOrUpdateAsync(
        Guid userId,
        byte[] credentialId,
        IdentityPasskeyData data,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Check.NotNull(credentialId, nameof(credentialId));
        Check.NotNull(data, nameof(data));

        return await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var existing = await PasskeyRepository.FindByCredentialIdAsync(
                credentialId,
                cancellationToken
            );
            var json = JsonConvert.SerializeObject(data);
            if (existing != null)
            {
                if (existing.UserId != userId)
                {
                    throw new UserFriendlyException(
                        "This passkey credential is already registered to another user."
                    );
                }

                existing.Data = json;
                await PasskeyRepository.UpdateAsync(existing);
                await UnitOfWorkManager.Current!.SaveChangesAsync();
                return existing;
            }

            var passkey = new IdentityUserPasskey(userId, credentialId, json, tenantId);
            await PasskeyRepository.InsertAsync(passkey);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
            return passkey;
        });
    }

    public virtual IdentityPasskeyData? GetPasskeyData(IdentityUserPasskey passkey)
    {
        Check.NotNull(passkey, nameof(passkey));
        if (string.IsNullOrWhiteSpace(passkey.Data))
        {
            return null;
        }

        return JsonConvert.DeserializeObject<IdentityPasskeyData>(passkey.Data!);
    }

    public virtual async Task RemoveAsync(
        Guid userId,
        byte[] credentialId,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await PasskeyRepository.DeleteAsync(userId, credentialId, cancellationToken);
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
            await PasskeyRepository.DeleteAllAsync(userId, cancellationToken);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }
}
