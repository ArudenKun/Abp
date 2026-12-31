using System;
using Microsoft.AspNet.Identity;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Owin;

namespace Volo.Abp.Identity.Owin;

public static class AbpIdentityOwinAppBuilderExtensions
{
    public static IAppBuilder UseAbpIdentityOwin(
        this IAppBuilder app,
        Action<AbpIdentityOwinOptions>? configure = null
    )
    {
        Check.NotNull(app, nameof(app));

        var options = new AbpIdentityOwinOptions();
        configure?.Invoke(options);

        app.SetDefaultSignInAsAuthenticationType(DefaultAuthenticationTypes.ApplicationCookie);

        app.UseCookieAuthentication(
            new CookieAuthenticationOptions
            {
                AuthenticationType = DefaultAuthenticationTypes.ApplicationCookie,
                AuthenticationMode = AuthenticationMode.Active,
                LoginPath = new PathString(options.LoginPath),
                CookieName = options.CookieName,
                ExpireTimeSpan = options.ExpireTimeSpan,
                SlidingExpiration = options.SlidingExpiration,
                CookieHttpOnly = options.CookieHttpOnly,
                CookieSecure = CookieSecureOption.SameAsRequest,
                Provider = new CookieAuthenticationProvider
                {
                    OnApplyRedirect = context =>
                    {
                        if (ShouldReturnUnauthorized(context.Request))
                        {
                            context.Response.StatusCode = 401;
                            return;
                        }

                        context.Response.Redirect(context.RedirectUri);
                    }
                }
            }
        );

        return app;
    }

    private static bool ShouldReturnUnauthorized(IOwinRequest request)
    {
        var path = request.Path.Value ?? string.Empty;
        if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var requestedWith = request.Headers.Get("X-Requested-With");
        if (string.Equals(requestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var accept = request.Headers.Get("Accept");
        return !string.IsNullOrEmpty(accept) &&
               accept!.IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
