using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace StandardSample.Web.HealthChecks;

public class StandardSampleDatabaseCheck : ITransientDependency
{
    protected IIdentityUserRepository IdentityUserRepository { get; }

    public StandardSampleDatabaseCheck(IIdentityUserRepository identityUserRepository)
    {
        IdentityUserRepository = identityUserRepository;
    }

    public virtual async Task<bool> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await IdentityUserRepository.GetCountAsync(cancellationToken: cancellationToken);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
