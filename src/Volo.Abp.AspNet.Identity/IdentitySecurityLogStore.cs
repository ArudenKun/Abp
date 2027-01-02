using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.SecurityLog;
using Volo.Abp.Uow;

namespace Volo.Abp.Identity;

public class IdentitySecurityLogStore : ISecurityLogStore, ITransientDependency
{
    protected IIdentitySecurityLogRepository? SecurityLogRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected AbpSecurityLogOptions Options { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public IdentitySecurityLogStore(
        IGuidGenerator guidGenerator,
        IOptions<AbpSecurityLogOptions> options,
        IUnitOfWorkManager unitOfWorkManager,
        IIdentitySecurityLogRepository? securityLogRepository = null
    )
    {
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        Options = Check.NotNull(options, nameof(options)).Value;
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
        SecurityLogRepository = securityLogRepository;
    }

    public virtual async Task SaveAsync(SecurityLogInfo securityLogInfo)
    {
        Check.NotNull(securityLogInfo, nameof(securityLogInfo));

        if (!Options.IsEnabled || SecurityLogRepository == null)
        {
            return;
        }

        if (securityLogInfo.CreationTime == default)
        {
            securityLogInfo.CreationTime = DateTime.Now;
        }

        var log = new IdentitySecurityLog(GuidGenerator, securityLogInfo);
        TrimToSchemaLimits(log);

        await UnitOfWorkManager.WithUnitOfWorkAsync(async () =>
        {
            await SecurityLogRepository.InsertAsync(log);
            await UnitOfWorkManager.Current!.SaveChangesAsync();
        });
    }

    protected virtual void TrimToSchemaLimits(IdentitySecurityLog log)
    {
        log.ApplicationName = Trim(log.ApplicationName, IdentitySecurityLogConsts.MaxApplicationNameLength);
        log.Identity = Trim(log.Identity, IdentitySecurityLogConsts.MaxIdentityLength);
        log.Action = Trim(log.Action, IdentitySecurityLogConsts.MaxActionLength);
        log.UserName = Trim(log.UserName, IdentitySecurityLogConsts.MaxUserNameLength);
        log.TenantName = Trim(log.TenantName, IdentitySecurityLogConsts.MaxTenantNameLength);
        log.ClientId = Trim(log.ClientId, IdentitySecurityLogConsts.MaxClientIdLength);
        log.CorrelationId = Trim(log.CorrelationId, IdentitySecurityLogConsts.MaxCorrelationIdLength);
        log.ClientIpAddress = Trim(log.ClientIpAddress, IdentitySecurityLogConsts.MaxClientIpAddressLength);
        log.BrowserInfo = Trim(log.BrowserInfo, IdentitySecurityLogConsts.MaxBrowserInfoLength);
    }

    protected virtual string? Trim(string? value, int maxLength)
    {
        if (value == null || value.Length <= maxLength)
        {
            return value;
        }

        return value.Substring(0, maxLength);
    }
}
