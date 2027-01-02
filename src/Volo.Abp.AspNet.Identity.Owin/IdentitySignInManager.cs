using System;
using System.Linq;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;

namespace Volo.Abp.Identity.Owin;

public class IdentitySignInManager : SignInManager<IdentityUser, Guid>
{
    private readonly IAuthenticationManager _authenticationManager;
    private readonly IdentityUserManager _userManager;
    private readonly IdentitySessionManager? _sessionManager;
    private readonly IdentitySecurityLogManager? _securityLogManager;
    private readonly IWebClientInfoProvider? _webClientInfoProvider;
    private readonly ICurrentPrincipalAccessor? _principalAccessor;

    public IdentitySignInManager(
        IdentityUserManager userManager,
        IAuthenticationManager authenticationManager,
        IdentitySessionManager? sessionManager = null,
        IdentitySecurityLogManager? securityLogManager = null,
        IWebClientInfoProvider? webClientInfoProvider = null,
        ICurrentPrincipalAccessor? principalAccessor = null
    )
        : base(userManager, authenticationManager)
    {
        _authenticationManager = Check.NotNull(authenticationManager, nameof(authenticationManager));
        _userManager = Check.NotNull(userManager, nameof(userManager));
        _sessionManager = sessionManager;
        _securityLogManager = securityLogManager;
        _webClientInfoProvider = webClientInfoProvider;
        _principalAccessor = principalAccessor;
    }

    public virtual void SignOut()
    {
        Volo.Abp.Threading.AsyncHelper.RunSync(SignOutAsync);
    }

    public virtual async Task SignOutAsync()
    {
        var principal = _principalAccessor?.Principal;
        var sessionId = principal?.FindFirst(AbpClaimTypes.SessionId)?.Value;
        var userName =
            principal?.FindFirst(AbpClaimTypes.UserName)?.Value
            ?? principal?.Identity?.Name;

        if (_sessionManager != null && !string.IsNullOrWhiteSpace(sessionId))
        {
            await _sessionManager.DeleteAsync(sessionId!);
        }

        if (_securityLogManager != null)
        {
            await _securityLogManager.SaveAsync(
                new IdentitySecurityLogContext
                {
                    Action = IdentitySecurityLogActionConsts.Logout,
                    Identity = userName,
                    UserName = userName
                }
            );
        }

        _authenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
    }

    public virtual async Task SignInWithClaimsAsync(
        IdentityUser user,
        bool isPersistent,
        ClaimsIdentity identity
    )
    {
        Check.NotNull(user, nameof(user));
        Check.NotNull(identity, nameof(identity));

        if (_sessionManager != null)
        {
            var sessionId =
                identity.FindFirst(AbpClaimTypes.SessionId)?.Value
                ?? _principalAccessor?.Principal?.FindFirst(AbpClaimTypes.SessionId)?.Value;

            if (string.IsNullOrWhiteSpace(sessionId))
            {
                var deviceInfo = Truncate(
                    _webClientInfoProvider?.DeviceInfo
                        ?? _webClientInfoProvider?.BrowserInfo,
                    IdentitySessionConsts.MaxDeviceInfoLength
                );
                var clientIpAddress = _webClientInfoProvider?.ClientIpAddress;
                var session = await _sessionManager.CreateAsync(
                    user.Id,
                    IdentitySessionDevices.Web,
                    deviceInfo,
                    null,
                    string.IsNullOrWhiteSpace(clientIpAddress)
                        ? null
                        : new[] { clientIpAddress! },
                    identity.FindTenantId() ?? user.TenantId
                );
                sessionId = session.SessionId;
            }
            else
            {
                var existing = await _sessionManager.FindAsync(sessionId!);
                if (existing == null)
                {
                    var deviceInfo = Truncate(
                        _webClientInfoProvider?.DeviceInfo
                            ?? _webClientInfoProvider?.BrowserInfo,
                        IdentitySessionConsts.MaxDeviceInfoLength
                    );
                    var clientIpAddress = _webClientInfoProvider?.ClientIpAddress;
                    var session = await _sessionManager.CreateAsync(
                        user.Id,
                        IdentitySessionDevices.Web,
                        deviceInfo,
                        null,
                        string.IsNullOrWhiteSpace(clientIpAddress)
                            ? null
                            : new[] { clientIpAddress! },
                        identity.FindTenantId() ?? user.TenantId
                    );
                    sessionId = session.SessionId;
                }
            }

            var existingClaim = identity.FindFirst(AbpClaimTypes.SessionId);
            if (existingClaim != null)
            {
                identity.RemoveClaim(existingClaim);
            }

            identity.AddClaim(new Claim(AbpClaimTypes.SessionId, sessionId!));
        }

        _authenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
        _authenticationManager.SignIn(
            new AuthenticationProperties { IsPersistent = isPersistent },
            identity
        );

        if (_securityLogManager != null)
        {
            await _securityLogManager.SaveAsync(
                IdentitySecurityLogActionConsts.LoginSucceeded,
                user.UserName,
                user.UserName
            );
        }

        await _userManager.UpdateLastSignInTimeAsync(user.Id);
    }

    protected virtual string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value!.Length <= maxLength)
        {
            return value;
        }

        return value.Substring(0, maxLength);
    }
}
