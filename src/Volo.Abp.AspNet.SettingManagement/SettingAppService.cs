using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Localization;
using Volo.Abp.Settings;

namespace Volo.Abp.SettingManagement;

[Authorize(SettingManagementPermissions.Settings)]
public class SettingAppService : ApplicationService, ISettingAppService
{
    public const string GlobalProviderName = "G";
    public const string TenantProviderName = "T";
    public const string UserProviderName = "U";

    protected ISettingDefinitionManager SettingDefinitionManager { get; }
    protected ISettingManagementStore SettingManagementStore { get; }

    public SettingAppService(
        ISettingDefinitionManager settingDefinitionManager,
        ISettingManagementStore settingManagementStore
    )
    {
        SettingDefinitionManager = Check.NotNull(
            settingDefinitionManager,
            nameof(settingDefinitionManager)
        );
        SettingManagementStore = Check.NotNull(settingManagementStore, nameof(settingManagementStore));
    }

    public virtual async Task<List<SettingItemDto>> GetListAsync(
        string providerName,
        string? providerKey
    )
    {
        providerName = NormalizeProviderName(providerName);
        providerKey = NormalizeProviderKey(providerName, providerKey);

        var definitions = (await SettingDefinitionManager.GetAllAsync())
            .OrderBy(definition => definition.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var storedValues = (await SettingManagementStore.GetListAsync(providerName, providerKey!))
            .GroupBy(value => value.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Value, StringComparer.Ordinal);

        var result = new List<SettingItemDto>();
        foreach (var definition in definitions)
        {
            var isOverridden = storedValues.TryGetValue(definition.Name, out var storedValue);
            var value = isOverridden
                ? storedValue
                : providerName == GlobalProviderName
                    ? definition.DefaultValue?.ToString()
                    : await SettingProvider.GetOrNullAsync(definition.Name);

            result.Add(
                new SettingItemDto
                {
                    Name = definition.Name,
                    DisplayName = LocalizeDisplayName(definition),
                    DefaultValue = definition.DefaultValue?.ToString() ?? string.Empty,
                    Value = value ?? string.Empty,
                    IsOverridden = isOverridden
                }
            );
        }

        return result;
    }

    public virtual async Task UpdateAsync(UpdateSettingDto input)
    {
        Check.NotNull(input, nameof(input));

        var providerName = NormalizeProviderName(input.ProviderName);
        var providerKey = NormalizeProviderKey(providerName, input.ProviderKey);
        await SettingDefinitionManager.GetAsync(input.Name);
        await SettingManagementStore.SetAsync(input.Name, input.Value ?? string.Empty, providerName, providerKey!);
    }

    public virtual async Task DeleteAsync(DeleteSettingDto input)
    {
        Check.NotNull(input, nameof(input));

        var providerName = NormalizeProviderName(input.ProviderName);
        var providerKey = NormalizeProviderKey(providerName, input.ProviderKey);
        await SettingDefinitionManager.GetAsync(input.Name);
        await SettingManagementStore.DeleteAsync(input.Name, providerName, providerKey!);
    }

    protected virtual string LocalizeDisplayName(SettingDefinition definition)
    {
        try
        {
            var localized = definition.DisplayName?.Localize(StringLocalizerFactory).Value;
            return string.IsNullOrWhiteSpace(localized) ? definition.Name : localized!;
        }
        catch
        {
            return definition.Name;
        }
    }

    protected virtual string NormalizeProviderName(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            throw new ArgumentException("Provider name is required.", nameof(providerName));
        }

        return providerName.Trim().ToUpperInvariant();
    }

    protected virtual string? NormalizeProviderKey(string providerName, string? providerKey)
    {
        switch (providerName)
        {
            case GlobalProviderName:
                return null;
            case UserProviderName:
            case TenantProviderName:
                if (string.IsNullOrWhiteSpace(providerKey))
                {
                    throw new ArgumentException(
                        "Provider key is required for user/tenant settings.",
                        nameof(providerKey)
                    );
                }

                return providerKey!.Trim();
            default:
                throw new ArgumentException(
                    "Unsupported setting provider: " + providerName,
                    nameof(providerName)
                );
        }
    }
}
