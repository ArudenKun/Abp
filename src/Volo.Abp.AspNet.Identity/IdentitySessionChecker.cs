using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public interface IIdentitySessionChecker
{
    Task<bool> IsValidAsync(string sessionId);
}

public class IdentitySessionChecker : IIdentitySessionChecker, ITransientDependency
{
    protected IIdentitySessionRepository SessionRepository { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentitySessionChecker(
        IIdentitySessionRepository sessionRepository,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        SessionRepository = Check.NotNull(sessionRepository, nameof(sessionRepository));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task<bool> IsValidAsync(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return false;
        }

        return await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var session = await SessionRepository.FindAsync(sessionId);
            if (session == null)
            {
                return false;
            }

            session.UpdateLastAccessedTime(DateTime.Now);
            await SessionRepository.UpdateAsync(session);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
            return true;
        });
    }
}
