using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.AspNet.Security;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Refreshes dynamic claims for the authenticated principal on each OWIN request, mirroring
/// modern ABP's <c>AbpDynamicClaimsMiddleware</c> on ASP.NET Core.
/// </summary>
public class AbpOwinDynamicClaimsMiddleware
{
    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        var services = context.GetAbpRequestServices();
        var options = services
            .GetRequiredService<IOptions<AbpClaimsPrincipalFactoryOptions>>()
            .Value;

        var principal = context.Request.User;
        if (options.IsDynamicClaimsEnabled &&
            principal?.Identity?.IsAuthenticated == true)
        {
            var authenticationType = principal.Identity.AuthenticationType;
            var factory = services.GetRequiredService<IAbpClaimsPrincipalFactory>();
            var dynamicPrincipal = await factory.CreateDynamicAsync(
                AbpClaimsPrincipalConverter.ToClaimsPrincipal(principal)
            );

            ApplyPrincipal(context, dynamicPrincipal);

            if (dynamicPrincipal?.Identity?.IsAuthenticated != true &&
                !string.IsNullOrWhiteSpace(authenticationType))
            {
                try
                {
                    context.Authentication?.SignOut(authenticationType!);
                }
                catch (InvalidOperationException)
                {
                    // No sign-out handler is registered for this authentication type (for example
                    // in a test pipeline); clearing the current principal is still sufficient.
                }
            }
        }

        await next();
    }

    protected virtual void ApplyPrincipal(IOwinContext context, ClaimsPrincipal? principal)
    {
        principal ??= new ClaimsPrincipal(new ClaimsIdentity());

        context.Request.User = principal;

        if (HttpContext.Current != null)
        {
            HttpContext.Current.User = principal;
        }

        Thread.CurrentPrincipal = principal;
    }
}
