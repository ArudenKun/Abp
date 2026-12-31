using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Owin;
using Volo.Abp.AspNet;
using Volo.Abp.AspNet.Owin;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;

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
                CookieSecure = options.CookieSecure,
                CookieSameSite = options.CookieSameSite,
                Provider = new CookieAuthenticationProvider
                {
                    OnValidateIdentity = CreateSecurityStampValidator(options),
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

    private static Func<CookieValidateIdentityContext, Task> CreateSecurityStampValidator(
        AbpIdentityOwinOptions options
    )
    {
        return async context =>
        {
            if (!options.ValidateSecurityStamp || options.SecurityStampValidationInterval <= TimeSpan.Zero)
            {
                return;
            }

            var issuedUtc = context.Properties.IssuedUtc;
            if (issuedUtc.HasValue &&
                DateTimeOffset.UtcNow - issuedUtc.Value < options.SecurityStampValidationInterval)
            {
                return;
            }

            var userIdValue =
                context.Identity.FindFirst(AbpClaimTypes.UserId)?.Value
                ?? context.Identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdValue, out var userId))
            {
                RejectIdentity(context);
                return;
            }

            var serviceProvider = ResolveServiceProvider(context.OwinContext);
            if (serviceProvider == null)
            {
                return;
            }

            using (var scope = serviceProvider.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<IdentityUserManager>();
                var user = await userManager.FindByIdAsync(userId);
                if (user == null || !user.IsActive)
                {
                    RejectIdentity(context);
                    return;
                }

                var securityStamp = await userManager.GetSecurityStampAsync(userId);
                var claimStamp = context.Identity.FindFirst("AspNet.Identity.SecurityStamp")?.Value;
                if (string.IsNullOrEmpty(claimStamp) ||
                    !string.Equals(claimStamp, securityStamp, StringComparison.Ordinal))
                {
                    RejectIdentity(context);
                }
            }
        };
    }

    private static IServiceProvider? ResolveServiceProvider(IOwinContext context)
    {
        var requestServices = context.Get<IServiceProvider>(AbpAspNetConsts.RequestServicesKey);
        if (requestServices != null)
        {
            return requestServices;
        }

        return AbpOwinBootstrapper.Current?.ServiceProvider;
    }

    private static void RejectIdentity(CookieValidateIdentityContext context)
    {
        context.RejectIdentity();
        context.OwinContext.Authentication?.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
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
