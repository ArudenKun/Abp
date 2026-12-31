using System;

namespace Volo.Abp.Identity.Owin;

public class AbpIdentityEmailOptions
{
    public bool UseFileDelivery { get; set; } = true;

    public string? FileDirectory { get; set; }

    public string FromAddress { get; set; } = "noreply@localhost";

    public string FromDisplayName { get; set; } = "ABP Application";

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 25;

    public string SmtpUserName { get; set; } = string.Empty;

    public string SmtpPassword { get; set; } = string.Empty;

    public bool EnableSsl { get; set; }

    public bool UseDefaultCredentials { get; set; } = true;

    public TimeSpan EmailConfirmationTokenLifespan { get; set; } = TimeSpan.FromDays(1);

    public TimeSpan PasswordResetTokenLifespan { get; set; } = TimeSpan.FromHours(1);
}
