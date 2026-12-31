using System;

namespace Volo.Abp.Identity.Owin;

public class AbpIdentityOwinOptions
{
    public string LoginPath { get; set; } = "/Account/Login";

    public string CookieName { get; set; } = ".AspNet.ApplicationCookie";

    public TimeSpan ExpireTimeSpan { get; set; } = TimeSpan.FromDays(14);

    public bool SlidingExpiration { get; set; } = true;

    public bool CookieHttpOnly { get; set; } = true;
}
