using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Authorization.Permissions;

namespace Volo.Abp.PermissionManagement;

public class AbpPermissionStore : IPermissionStore
{
    private readonly IPermissionGrantRepository _permissionGrantRepository;

    public AbpPermissionStore(IPermissionGrantRepository permissionGrantRepository)
    {
        _permissionGrantRepository = Check.NotNull(
            permissionGrantRepository,
            nameof(permissionGrantRepository)
        );
    }

    public virtual async Task<bool> IsGrantedAsync(
        string name,
        string providerName,
        string providerKey
    )
    {
        var grant = await _permissionGrantRepository.FindAsync(name, providerName, providerKey);
        return grant != null;
    }

    public virtual async Task<MultiplePermissionGrantResult> IsGrantedAsync(
        string[] names,
        string providerName,
        string providerKey
    )
    {
        var result = new MultiplePermissionGrantResult(names, PermissionGrantResult.Undefined);
        if (names == null || names.Length == 0)
        {
            return result;
        }

        var grants = await _permissionGrantRepository.GetListAsync(
            names,
            providerName,
            providerKey
        );
        var grantedNames = new HashSet<string>(
            grants.Select(grant => grant.Name),
            StringComparer.Ordinal
        );

        foreach (var name in names)
        {
            result.Result[name] = grantedNames.Contains(name)
                ? PermissionGrantResult.Granted
                : PermissionGrantResult.Undefined;
        }

        return result;
    }
}
