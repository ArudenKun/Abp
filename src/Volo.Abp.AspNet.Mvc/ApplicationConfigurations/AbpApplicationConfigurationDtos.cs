using System;
using System.Collections.Generic;
using Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending;

namespace Volo.Abp.AspNet.Mvc.ApplicationConfigurations;

public class AbpApplicationConfigurationDto
{
    public AbpApplicationAuthConfigurationDto Auth { get; set; } = new();

    public AbpApplicationSettingConfigurationDto Setting { get; set; } = new();

    public AbpCurrentUserDto CurrentUser { get; set; } = new();

    public AbpCurrentTenantDto CurrentTenant { get; set; } = new();

    public AbpMultiTenancyInfoDto MultiTenancy { get; set; } = new();

    public AbpApplicationFeatureConfigurationDto Features { get; set; } = new();

    public AbpApplicationGlobalFeatureConfigurationDto GlobalFeatures { get; set; } = new();

    public AbpTimingDto Timing { get; set; } = new();

    public AbpClockDto Clock { get; set; } = new();

    public AbpApplicationInfoDto Application { get; set; } = new();

    public ObjectExtensionsDto ObjectExtensions { get; set; } = new();
}

public class AbpApplicationAuthConfigurationDto
{
    public Dictionary<string, bool> GrantedPolicies { get; set; } = new();
}

public class AbpApplicationSettingConfigurationDto
{
    public Dictionary<string, string?> Values { get; set; } = new();
}

public class AbpApplicationFeatureConfigurationDto
{
    public Dictionary<string, string?> Values { get; set; } = new();
}

public class AbpApplicationGlobalFeatureConfigurationDto
{
    public List<string> EnabledFeatures { get; set; } = new();
}

public class AbpCurrentUserDto
{
    public bool IsAuthenticated { get; set; }

    public Guid? Id { get; set; }

    public Guid? TenantId { get; set; }

    public string? UserName { get; set; }

    public string? Name { get; set; }

    public string? SurName { get; set; }

    public string? Email { get; set; }

    public bool EmailVerified { get; set; }

    public string? PhoneNumber { get; set; }

    public bool PhoneNumberVerified { get; set; }

    public string[] Roles { get; set; } = Array.Empty<string>();
}

public class AbpCurrentTenantDto
{
    public Guid? Id { get; set; }

    public string? Name { get; set; }

    public bool IsAvailable { get; set; }
}

public class AbpMultiTenancyInfoDto
{
    public bool IsEnabled { get; set; }

    public string? UserSharingStrategy { get; set; }
}

public class AbpTimingDto
{
    public AbpTimeZoneDto TimeZone { get; set; } = new();
}

public class AbpTimeZoneDto
{
    public string? Windows { get; set; }

    public string? Iana { get; set; }
}

public class AbpClockDto
{
    public string? Kind { get; set; }
}

public class AbpApplicationInfoDto
{
    public string Name { get; set; } = "SampleApp";
}

public class AbpApplicationLocalizationDto
{
    public string CultureName { get; set; } = "en";

    public AbpCurrentCultureDto CurrentCulture { get; set; } = new();

    public List<AbpLanguageDto> Languages { get; set; } = new();

    public Dictionary<string, Dictionary<string, string>> Values { get; set; } = new();

    public string? DefaultResourceName { get; set; }
}

public class AbpCurrentCultureDto
{
    public string Name { get; set; } = "en";

    public string DisplayName { get; set; } = "en";

    public string EnglishName { get; set; } = "en";

    public string NativeName { get; set; } = "English";

    public string CultureName { get; set; } = "en";

    public string ThreeLetterIsoLanguageName { get; set; } = "eng";

    public string TwoLetterIsoLanguageName { get; set; } = "en";

    public bool IsRightToLeft { get; set; }

    public AbpDateTimeFormatDto DateTimeFormat { get; set; } = new();
}

public class AbpDateTimeFormatDto
{
    public string? CalendarAlgorithmType { get; set; }

    public string? DateTimeFormatLong { get; set; }

    public string? ShortDatePattern { get; set; }

    public string? FullDateTimePattern { get; set; }

    public string? DateSeparator { get; set; }

    public string? ShortTimePattern { get; set; }

    public string? LongTimePattern { get; set; }
}

public class AbpLanguageDto
{
    public string CultureName { get; set; } = "en";

    public string UiCultureName { get; set; } = "en";

    public string DisplayName { get; set; } = "English";
}
