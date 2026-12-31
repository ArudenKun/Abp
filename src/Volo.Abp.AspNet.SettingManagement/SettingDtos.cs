using System.Collections.Generic;
using System.Threading.Tasks;

namespace Volo.Abp.SettingManagement;

public class SettingItemDto
{
    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string DefaultValue { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public bool IsOverridden { get; set; }
}

public class UpdateSettingDto
{
    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public string ProviderName { get; set; } = string.Empty;

    public string? ProviderKey { get; set; }
}

public class DeleteSettingDto
{
    public string Name { get; set; } = string.Empty;

    public string ProviderName { get; set; } = string.Empty;

    public string? ProviderKey { get; set; }
}

public interface ISettingAppService
{
    Task<List<SettingItemDto>> GetListAsync(string providerName, string? providerKey);

    Task UpdateAsync(UpdateSettingDto input);

    Task DeleteAsync(DeleteSettingDto input);
}
