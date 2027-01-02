using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentityClaimTypeManager : ITransientDependency
{
    protected IIdentityClaimTypeRepository ClaimTypeRepository { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentityClaimTypeManager(
        IIdentityClaimTypeRepository claimTypeRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        ClaimTypeRepository = Check.NotNull(claimTypeRepository, nameof(claimTypeRepository));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task<IdentityClaimType> CreateAsync(IdentityClaimType claimType)
    {
        Check.NotNull(claimType, nameof(claimType));
        claimType.SetName(claimType.Name);
        ValidateRegex(claimType.Regex);

        if (await ClaimTypeRepository.AnyAsync(claimType.Name))
        {
            throw new UserFriendlyException(
                $"A claim type with name '{claimType.Name}' already exists."
            );
        }

        if (claimType.CreationTime == default)
        {
            claimType.CreationTime = DateTime.Now;
        }

        return await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await ClaimTypeRepository.InsertAsync(claimType);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
            return claimType;
        });
    }

    public virtual async Task<IdentityClaimType> UpdateAsync(IdentityClaimType claimType)
    {
        Check.NotNull(claimType, nameof(claimType));
        claimType.SetName(claimType.Name);
        ValidateRegex(claimType.Regex);

        var duplicate = await UnitOfWorkManager.WithUnitOfWorkAsync(() =>
            ClaimTypeRepository.FirstOrDefaultAsync(x => x.Name == claimType.Name && x.Id != claimType.Id)
        );
        if (duplicate != null)
        {
            throw new UserFriendlyException(
                $"A claim type with name '{claimType.Name}' already exists."
            );
        }

        return await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await ClaimTypeRepository.UpdateAsync(claimType);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
            return claimType;
        });
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var claimType = await ClaimTypeRepository.FindAsync(id);
            if (claimType == null)
            {
                return;
            }

            if (claimType.IsStatic)
            {
                throw new UserFriendlyException("Static claim types can not be deleted.");
            }

            await ClaimTypeRepository.DeleteAsync(claimType);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    protected virtual void ValidateRegex(string? regex)
    {
        if (string.IsNullOrWhiteSpace(regex))
        {
            return;
        }

        try
        {
            _ = new Regex(regex!);
        }
        catch (ArgumentException exception)
        {
            throw new UserFriendlyException("Invalid regular expression: " + exception.Message);
        }
    }
}
