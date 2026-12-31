using System;

namespace Volo.Abp.Identity;

public class AbpIdentityOptions
{
    public string AdminUserName { get; set; } = "admin";

    public string AdminEmail { get; set; } = "admin@abp.io";

    public bool IsEmailConfirmationRequiredForLogin { get; set; }

    public bool IsSelfRegistrationEnabled { get; set; } = true;

    public bool UserLockoutEnabledByDefault { get; set; } = true;

    public TimeSpan DefaultAccountLockoutTimeSpan { get; set; } = TimeSpan.FromMinutes(5);

    public int MaxFailedAccessAttemptsBeforeLockout { get; set; } = 5;
}
