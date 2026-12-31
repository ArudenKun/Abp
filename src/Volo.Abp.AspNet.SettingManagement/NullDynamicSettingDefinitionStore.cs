using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Settings;

namespace Volo.Abp.SettingManagement;

/// <summary>
/// Static setting definitions are provided by SettingDefinitionProvider classes.
/// Dynamic definition storage is not enabled on this EF6 integration.
/// </summary>
public class NullDynamicSettingDefinitionStore : IDynamicSettingDefinitionStore
{
    public virtual Task<SettingDefinition> GetAsync(string name)
    {
        throw new AbpException("Dynamic setting definitions are not enabled: " + name);
    }

    public virtual Task<SettingDefinition?> GetOrNullAsync(string name)
    {
        return Task.FromResult<SettingDefinition?>(null);
    }

    public virtual Task<IReadOnlyList<SettingDefinition>> GetAllAsync()
    {
        return Task.FromResult<IReadOnlyList<SettingDefinition>>(Array.Empty<SettingDefinition>());
    }
}
