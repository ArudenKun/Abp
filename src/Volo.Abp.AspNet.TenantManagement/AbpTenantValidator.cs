using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.TenantManagement;

public interface ITenantValidator
{
    Task ValidateAsync(Tenant tenant);
}

public class AbpTenantValidator : ITenantValidator, ITransientDependency
{
    protected ITenantRepository TenantRepository { get; }

    public AbpTenantValidator(ITenantRepository tenantRepository)
    {
        TenantRepository = Check.NotNull(tenantRepository, nameof(tenantRepository));
    }

    public virtual async Task ValidateAsync(Tenant tenant)
    {
        Check.NotNull(tenant, nameof(tenant));
        Check.NotNullOrWhiteSpace(tenant.Name, nameof(tenant.Name));
        Check.NotNullOrWhiteSpace(tenant.NormalizedName, nameof(tenant.NormalizedName));

        var tenantByName = await TenantRepository.FindByNameAsync(
            tenant.NormalizedName,
            includeDetails: true
        );

        if (tenantByName != null && tenantByName.Id != tenant.Id)
        {
            throw new BusinessException("Volo.Abp.TenantManagement:DuplicateTenantName")
                .WithData(nameof(Tenant.Name), tenant.NormalizedName);
        }
    }
}
