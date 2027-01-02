using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentitySessionManager : ITransientDependency
{
    protected IIdentitySessionRepository SessionRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentitySessionManager(
        IIdentitySessionRepository sessionRepository,
        IGuidGenerator guidGenerator,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        SessionRepository = Check.NotNull(sessionRepository, nameof(sessionRepository));
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task<IdentitySession> CreateAsync(
        Guid userId,
        string device = IdentitySessionDevices.Web,
        string? deviceInfo = null,
        string? clientId = null,
        IEnumerable<string>? ipAddresses = null,
        Guid? tenantId = null,
        DateTime? signedIn = null
    )
    {
        Check.NotDefaultOrNull<Guid>(userId, nameof(userId));

        var session = new IdentitySession(
            GuidGenerator.Create(),
            GuidGenerator.Create().ToString("N"),
            string.IsNullOrWhiteSpace(device) ? IdentitySessionDevices.Web : device,
            deviceInfo,
            userId,
            tenantId,
            clientId,
            null,
            signedIn ?? DateTime.Now,
            null
        );
        if (ipAddresses != null)
        {
            session.SetIpAddresses(ipAddresses);
        }

        return await CreateAsync(session);
    }

    public virtual async Task<IdentitySession> CreateAsync(IdentitySession session)
    {
        Check.NotNull(session, nameof(session));

        if (session.Id == Guid.Empty)
        {
            EntityHelper.TrySetId(session, () => GuidGenerator.Create());
        }

        if (string.IsNullOrWhiteSpace(session.SessionId))
        {
            session.SessionId = GuidGenerator.Create().ToString("N");
        }

        if (session.SignedIn == default)
        {
            session.SignedIn = DateTime.Now;
        }

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await SessionRepository.InsertAsync(session);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });

        return session;
    }

    public virtual Task<IdentitySession?> FindAsync(
        string sessionId,
        CancellationToken cancellationToken = default
    )
    {
        return SessionRepository.FindAsync(sessionId, cancellationToken);
    }

    public virtual async Task<IdentitySession?> FindAsync(Guid id)
    {
        return await SessionRepository.FindAsync(id);
    }

    public virtual async Task UpdateLastAccessedAsync(
        string sessionId,
        DateTime? lastAccessed = null,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var session = await SessionRepository.FindAsync(sessionId, cancellationToken);
            if (session == null)
            {
                return;
            }

            session.UpdateLastAccessedTime(lastAccessed);
            await SessionRepository.UpdateAsync(session);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var session = await SessionRepository.FindAsync(id, cancellationToken: cancellationToken);
            if (session == null)
            {
                return;
            }

            await SessionRepository.DeleteAsync(session);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteAsync(
        string sessionId,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            var session = await SessionRepository.FindAsync(sessionId, cancellationToken);
            if (session == null)
            {
                return;
            }

            await SessionRepository.DeleteAsync(session);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteAllAsync(
        Guid userId,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await SessionRepository.DeleteAllAsync(userId, tenantId, cancellationToken);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteAllAsync(
        Guid userId,
        string device,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await SessionRepository.DeleteAllAsync(userId, device, tenantId, cancellationToken);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task DeleteInactiveAsync(
        TimeSpan inactiveDuration,
        CancellationToken cancellationToken = default
    )
    {
        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await SessionRepository.DeleteAllAsync(inactiveDuration, cancellationToken);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    public virtual async Task<List<IdentitySession>> GetListAsync(
        string? sorting = null,
        int maxResultCount = 50,
        int skipCount = 0,
        Guid? userId = null,
        string? device = null,
        string? clientId = null,
        CancellationToken cancellationToken = default
    )
    {
        return await SessionRepository.GetListAsync(
            sorting,
            maxResultCount,
            skipCount,
            userId,
            device,
            clientId,
            cancellationToken
        );
    }

    public virtual Task<long> GetCountAsync(
        Guid? userId = null,
        string? device = null,
        string? clientId = null,
        CancellationToken cancellationToken = default
    )
    {
        return SessionRepository.GetCountAsync(userId, device, clientId, cancellationToken);
    }
}
