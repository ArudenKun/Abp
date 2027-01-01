using System.Collections.Generic;
using Volo.Abp.Collections;

namespace Volo.Abp.PermissionManagement;

public class PermissionManagementOptions
{
    public Dictionary<string, string> ProviderPolicies { get; }

    public ITypeList<IResourcePermissionManagementProvider> ResourceManagementProviders { get; }

    public ITypeList<IResourcePermissionProviderKeyLookupService> ResourcePermissionProviderKeyLookupServices { get; }

    public PermissionManagementOptions()
    {
        ProviderPolicies = new Dictionary<string, string>();
        ResourceManagementProviders = new TypeList<IResourcePermissionManagementProvider>();
        ResourcePermissionProviderKeyLookupServices =
            new TypeList<IResourcePermissionProviderKeyLookupService>();
    }
}
