using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Principal;
using System.Web.Security;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.AspNet.Security;

/// <summary>
/// Converts legacy ASP.NET <see cref="IPrincipal"/> implementations (for example FormsAuthentication
/// <see cref="RolePrincipal"/> or <see cref="GenericPrincipal"/>) to a <see cref="ClaimsPrincipal"/>
/// understood by modern ABP (<c>ICurrentUser</c>, <c>ICurrentPrincipalAccessor</c>, etc.).
/// </summary>
public static class AbpClaimsPrincipalConverter
{
    public static ClaimsPrincipal ToClaimsPrincipal(IPrincipal? principal)
    {
        if (principal == null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        if (principal is ClaimsPrincipal claimsPrincipal)
        {
            return claimsPrincipal;
        }

        var identity = principal.Identity;
        if (identity == null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        if (identity is ClaimsIdentity claimsIdentity)
        {
            return new ClaimsPrincipal(claimsIdentity);
        }

        var claims = new List<Claim>();

        if (!string.IsNullOrWhiteSpace(identity.Name))
        {
            claims.Add(new Claim(AbpClaimTypes.UserName, identity.Name!, ClaimValueTypes.String));
        }

        // RolePrincipal is the standard ASP.NET (FormsAuthentication) principal that can enumerate roles.
        if (principal is RolePrincipal rolePrincipal)
        {
            try
            {
                foreach (var role in rolePrincipal.GetRoles())
                {
                    if (!string.IsNullOrWhiteSpace(role))
                    {
                        claims.Add(new Claim(AbpClaimTypes.Role, role, ClaimValueTypes.String));
                    }
                }
            }
            catch (Exception)
            {
                // GetRoles may fail if the role manager is unavailable. Keep the identity/name claims.
            }
        }

        var convertedIdentity = new ClaimsIdentity(
            claims,
            identity.AuthenticationType,
            AbpClaimTypes.UserName,
            AbpClaimTypes.Role
        );

        return new ClaimsPrincipal(convertedIdentity);
    }
}
