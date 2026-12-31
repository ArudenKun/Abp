using System;
using System.Text;
using System.Web;
using System.Web.Security;

namespace Volo.Abp.Identity.Owin;

public class AbpTwoFactorAuthState
{
    public Guid UserId { get; set; }
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public static class AbpTwoFactorAuthCookie
{
    private const string CookieName = ".Abp.TwoFactor";
    private const string Purpose = "Abp.TwoFactor.Auth";

    public static void Set(
        HttpContextBase httpContext,
        Guid userId,
        bool rememberMe,
        string? returnUrl
    )
    {
        Check.NotNull(httpContext, nameof(httpContext));

        var url = Convert.ToBase64String(Encoding.UTF8.GetBytes(returnUrl ?? string.Empty));
        var payload = userId.ToString("N") + "|" + (rememberMe ? "1" : "0") + "|" + url;
        var protectedBytes = MachineKey.Protect(Encoding.UTF8.GetBytes(payload), Purpose);

        var cookie = new HttpCookie(CookieName, Convert.ToBase64String(protectedBytes))
        {
            HttpOnly = true,
            Secure = httpContext.Request.IsSecureConnection,
            Path = httpContext.Request.ApplicationPath ?? "/",
            Expires = DateTime.UtcNow.AddMinutes(10)
        };

        httpContext.Response.Cookies.Set(cookie);
    }

    public static bool TryGet(HttpCookieCollection cookies, out AbpTwoFactorAuthState state)
    {
        state = new AbpTwoFactorAuthState();

        var cookie = cookies?[CookieName];
        if (cookie == null || string.IsNullOrWhiteSpace(cookie.Value))
        {
            return false;
        }

        try
        {
            var protectedBytes = Convert.FromBase64String(cookie.Value);
            var payload = Encoding.UTF8.GetString(
                MachineKey.Unprotect(protectedBytes, Purpose)
            );
            var parts = payload.Split('|');
            if (parts.Length < 3 || !Guid.TryParseExact(parts[0], "N", out var userId))
            {
                return false;
            }

            state.UserId = userId;
            state.RememberMe = parts[1] == "1";
            state.ReturnUrl = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void Clear(HttpContextBase httpContext)
    {
        Check.NotNull(httpContext, nameof(httpContext));
        var cookie = new HttpCookie(CookieName, string.Empty)
        {
            HttpOnly = true,
            Secure = httpContext.Request.IsSecureConnection,
            Path = httpContext.Request.ApplicationPath ?? "/",
            Expires = DateTime.UtcNow.AddDays(-1)
        };
        httpContext.Response.Cookies.Set(cookie);
    }
}
