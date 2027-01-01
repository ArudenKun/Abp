using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending;
using Volo.Abp.AspNet.Mvc.ApplicationConfigurations.ObjectExtending;
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.Json;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Mvc.ApplicationConfigurations;

/// <summary>
/// Builds the client side ABP application configuration object and its JavaScript script.
/// Mirrors the useful parts of modern ABP's application-configuration endpoint for MVC 5.
/// </summary>
public class AbpApplicationConfigurationScriptBuilder
{
    protected ICurrentUser CurrentUser { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected AbpMultiTenancyOptions MultiTenancyOptions { get; }
    protected ISettingDefinitionManager SettingDefinitionManager { get; }
    protected ISettingProvider SettingProvider { get; }
    protected IFeatureDefinitionManager FeatureDefinitionManager { get; }
    protected IFeatureChecker FeatureChecker { get; }
    protected IPermissionDefinitionManager PermissionDefinitionManager { get; }
    protected IPermissionChecker PermissionChecker { get; }
    protected AbpClockOptions ClockOptions { get; }
    protected AbpAspNetMvcOptions MvcOptions { get; }
    protected IJsonSerializer JsonSerializer { get; }
    protected ICachedObjectExtensionsDtoService ObjectExtensionsDtoService { get; }
    protected AbpAntiForgeryOptions AntiForgeryOptions { get; }

    public AbpApplicationConfigurationScriptBuilder(
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IOptions<AbpMultiTenancyOptions> multiTenancyOptions,
        ISettingDefinitionManager settingDefinitionManager,
        ISettingProvider settingProvider,
        IFeatureDefinitionManager featureDefinitionManager,
        IFeatureChecker featureChecker,
        IPermissionDefinitionManager permissionDefinitionManager,
        IPermissionChecker permissionChecker,
        IOptions<AbpClockOptions> clockOptions,
        IOptions<AbpAspNetMvcOptions> mvcOptions,
        IJsonSerializer jsonSerializer,
        ICachedObjectExtensionsDtoService objectExtensionsDtoService,
        IOptions<AbpAntiForgeryOptions> antiForgeryOptions)
    {
        CurrentUser = currentUser;
        CurrentTenant = currentTenant;
        MultiTenancyOptions = multiTenancyOptions.Value;
        SettingDefinitionManager = settingDefinitionManager;
        SettingProvider = settingProvider;
        FeatureDefinitionManager = featureDefinitionManager;
        FeatureChecker = featureChecker;
        PermissionDefinitionManager = permissionDefinitionManager;
        PermissionChecker = permissionChecker;
        ClockOptions = clockOptions.Value;
        MvcOptions = mvcOptions.Value;
        JsonSerializer = jsonSerializer;
        ObjectExtensionsDtoService = objectExtensionsDtoService;
        AntiForgeryOptions = antiForgeryOptions.Value;
    }

    public virtual async Task<AbpApplicationConfigurationDto> BuildAsync()
    {
        var configuration = new AbpApplicationConfigurationDto
        {
            CurrentUser = GetCurrentUser(),
            CurrentTenant = GetCurrentTenant(),
            MultiTenancy = new AbpMultiTenancyInfoDto
            {
                IsEnabled = MultiTenancyOptions.IsEnabled,
                UserSharingStrategy = MultiTenancyOptions.UserSharingStrategy.ToString()
            },
            Clock = new AbpClockDto
            {
                Kind = ClockOptions.Kind.ToString()
            },
            Timing = new AbpTimingDto
            {
                TimeZone = new AbpTimeZoneDto
                {
                    Windows = TimeZoneInfo.Local.Id,
                    Iana = null
                }
            },
            Application = new AbpApplicationInfoDto
            {
                Name = string.IsNullOrWhiteSpace(MvcOptions.ApplicationName)
                    ? "SampleApp"
                    : MvcOptions.ApplicationName
            },
            GlobalFeatures = new AbpApplicationGlobalFeatureConfigurationDto
            {
                EnabledFeatures = GlobalFeatureManager.Instance.GetEnabledFeatureNames().ToList()
            },
            ObjectExtensions = ObjectExtensionsDtoService.Get()
        };

        configuration.Setting = await GetSettingConfigurationAsync();
        configuration.Features = await GetFeatureConfigurationAsync();
        configuration.Auth = await GetAuthConfigurationAsync();

        return configuration;
    }

    public virtual string BuildScript(AbpApplicationConfigurationDto configuration)
    {
        Check.NotNull(configuration, nameof(configuration));

        var json = JsonSerializer.Serialize(configuration, camelCase: true)
            .Replace("<", "\\u003c");

        return "(function (abp) {\n"
               + "    abp.configuration = " + json + ";\n"
               + "    abp.security = abp.security || {};\n"
               + "    abp.security.antiForgery = abp.security.antiForgery || {};\n"
               + "    abp.security.antiForgery.tokenCookieName = "
               + ToJavaScriptSingleQuotedString(AntiForgeryOptions.TokenCookie.Name) + ";\n"
               + "    abp.security.antiForgery.tokenHeaderName = "
               + ToJavaScriptSingleQuotedString(AntiForgeryOptions.TokenHeaderName) + ";\n"
               + "    if (abp.setApplicationConfiguration) {\n"
               + "        abp.setApplicationConfiguration(abp.configuration);\n"
               + "    }\n"
               + "})(window.abp = window.abp || {});\n";
    }

    protected virtual string ToJavaScriptSingleQuotedString(string? value)
    {
        return "'"
               + (value ?? string.Empty)
                   .Replace("\\", "\\\\")
                   .Replace("'", "\\'")
                   .Replace("\r", "\\r")
                   .Replace("\n", "\\n")
               + "'";
    }

    protected virtual AbpCurrentUserDto GetCurrentUser()
    {
        return new AbpCurrentUserDto
        {
            IsAuthenticated = CurrentUser.IsAuthenticated,
            Id = CurrentUser.Id,
            TenantId = CurrentUser.TenantId,
            UserName = CurrentUser.UserName,
            Name = CurrentUser.Name,
            SurName = CurrentUser.SurName,
            Email = CurrentUser.Email,
            EmailVerified = CurrentUser.EmailVerified,
            PhoneNumber = CurrentUser.PhoneNumber,
            PhoneNumberVerified = CurrentUser.PhoneNumberVerified,
            Roles = CurrentUser.Roles ?? Array.Empty<string>()
        };
    }

    protected virtual AbpCurrentTenantDto GetCurrentTenant()
    {
        return new AbpCurrentTenantDto
        {
            Id = CurrentTenant.Id,
            Name = CurrentTenant.Name,
            IsAvailable = CurrentTenant.IsAvailable
        };
    }

    protected virtual async Task<AbpApplicationSettingConfigurationDto> GetSettingConfigurationAsync()
    {
        var result = new AbpApplicationSettingConfigurationDto();

        var definitions = await SettingDefinitionManager.GetAllAsync();
        var visibleNames = definitions
            .Where(definition => definition.IsVisibleToClients)
            .Select(definition => definition.Name)
            .ToArray();

        if (visibleNames.Length == 0)
        {
            return result;
        }

        var values = await SettingProvider.GetAllAsync(visibleNames);
        foreach (var value in values)
        {
            result.Values[value.Name] = value.Value;
        }

        return result;
    }

    protected virtual async Task<AbpApplicationFeatureConfigurationDto> GetFeatureConfigurationAsync()
    {
        var result = new AbpApplicationFeatureConfigurationDto();

        var definitions = await FeatureDefinitionManager.GetAllAsync();
        foreach (var definition in definitions.Where(definition => definition.IsVisibleToClients))
        {
            result.Values[definition.Name] = await FeatureChecker.GetOrNullAsync(definition.Name);
        }

        return result;
    }

    protected virtual async Task<AbpApplicationAuthConfigurationDto> GetAuthConfigurationAsync()
    {
        var result = new AbpApplicationAuthConfigurationDto();

        var permissionDefinitions = await PermissionDefinitionManager.GetPermissionsAsync();
        var permissionNames = permissionDefinitions
            .Select(permission => permission.Name)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (permissionNames.Length == 0)
        {
            return result;
        }

        var grantResult = await PermissionChecker.IsGrantedAsync(permissionNames);
        foreach (var grant in grantResult.Result)
        {
            if (grant.Value == PermissionGrantResult.Granted)
            {
                result.GrantedPolicies[grant.Key] = true;
            }
        }

        return result;
    }
}
