using Abp.AspNet.SampleApp.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.SettingManagement;

namespace Abp.AspNet.SampleApp.Controllers;

public class SettingEditItem
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string DefaultValue { get; set; } = string.Empty;
    public string CurrentValue { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool WasOverridden { get; set; }
    public bool Clear { get; set; }
}

public class SettingsPageModel
{
    public List<SettingEditItem> GlobalSettings { get; set; } = new List<SettingEditItem>();
    public List<SettingEditItem> UserSettings { get; set; } = new List<SettingEditItem>();
}

[AbpMvcAuthorize("AbpSettingManagement.Settings")]
public class SettingsController : AbpController
{
    private readonly ISettingAppService _settingAppService;

    public SettingsController(ISettingAppService settingAppService)
    {
        LocalizationResource = typeof(SampleAppResource);
        _settingAppService = Check.NotNull(settingAppService, nameof(settingAppService));
    }

    [HttpGet]
    public virtual async Task<ActionResult> Index()
    {
        var model = new SettingsPageModel
        {
            GlobalSettings = MapItems(await _settingAppService.GetListAsync(
                SettingAppService.GlobalProviderName,
                null
            ))
        };

        var userId = User?.Identity?.GetUserId();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            model.UserSettings = MapItems(await _settingAppService.GetListAsync(
                SettingAppService.UserProviderName,
                userId
            ));
        }

        return View(model);
    }

    [HttpPost]
    public virtual async Task<ActionResult> Update(
        string providerName,
        string? providerKey,
        List<SettingEditItem>? settings
    )
    {
        providerName = (providerName ?? string.Empty).Trim().ToUpperInvariant();
        if (providerName != SettingAppService.GlobalProviderName &&
            providerName != SettingAppService.UserProviderName)
        {
            return HttpNotFound();
        }

        if (providerName == SettingAppService.UserProviderName)
        {
            providerKey = User?.Identity?.GetUserId();
            if (string.IsNullOrWhiteSpace(providerKey))
            {
                return new HttpUnauthorizedResult();
            }
        }
        else
        {
            providerKey = null;
        }

        foreach (var item in settings ?? new List<SettingEditItem>())
        {
            if (string.IsNullOrWhiteSpace(item.Name))
            {
                continue;
            }

            if (item.Clear)
            {
                if (item.WasOverridden)
                {
                    await _settingAppService.DeleteAsync(new DeleteSettingDto
                    {
                        Name = item.Name,
                        ProviderName = providerName,
                        ProviderKey = providerKey
                    });
                }

                continue;
            }

            if (!string.Equals(item.Value, item.CurrentValue, StringComparison.Ordinal))
            {
                await _settingAppService.UpdateAsync(new UpdateSettingDto
                {
                    Name = item.Name,
                    Value = item.Value ?? string.Empty,
                    ProviderName = providerName,
                    ProviderKey = providerKey
                });
            }
        }

        TempData["SuccessMessage"] = L("Settings:Updated");
        return RedirectToAction(nameof(Index));
    }

    private static List<SettingEditItem> MapItems(List<SettingItemDto> items)
    {
        return items.Select(item => new SettingEditItem
        {
            Name = item.Name,
            DisplayName = item.DisplayName,
            DefaultValue = item.DefaultValue,
            CurrentValue = item.Value,
            Value = item.Value,
            WasOverridden = item.IsOverridden
        }).ToList();
    }
}
