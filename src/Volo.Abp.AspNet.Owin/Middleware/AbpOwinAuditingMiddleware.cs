using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.Auditing;
using Volo.Abp.Uow;
using Volo.Abp.Users;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Creates an auditing scope for each OWIN request and saves the audit log when needed.
/// Mirrors modern ABP's <c>AbpAuditingMiddleware</c>.
/// </summary>
public class AbpOwinAuditingMiddleware
{
    private readonly IAuditingManager _auditingManager;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly AbpAuditingOptions _auditingOptions;
    private readonly AbpAspNetAuditingOptions _aspNetAuditingOptions;
    private readonly AbpAspNetOwinOptions _owinOptions;

    public AbpOwinAuditingMiddleware(
        IAuditingManager auditingManager,
        ICurrentUser currentUser,
        IUnitOfWorkManager unitOfWorkManager,
        IOptions<AbpAuditingOptions> auditingOptions,
        IOptions<AbpAspNetAuditingOptions> aspNetAuditingOptions,
        IOptions<AbpAspNetOwinOptions> owinOptions)
    {
        _auditingManager = auditingManager;
        _currentUser = currentUser;
        _unitOfWorkManager = unitOfWorkManager;
        _auditingOptions = auditingOptions.Value;
        _aspNetAuditingOptions = aspNetAuditingOptions.Value;
        _owinOptions = owinOptions.Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_owinOptions.EnableAuditing || !_auditingOptions.IsEnabled || IsIgnoredUrl(context))
        {
            await next();
            return;
        }

        var hasError = false;

        using (var saveHandle = _auditingManager.BeginScope())
        {
            try
            {
                await next();

                if (_auditingManager.Current!.Log.Exceptions.Any())
                {
                    hasError = true;
                }
            }
            catch (Exception ex)
            {
                hasError = true;

                if (!_auditingManager.Current!.Log.Exceptions.Contains(ex))
                {
                    _auditingManager.Current!.Log.Exceptions.Add(ex);
                }

                throw;
            }
            finally
            {
                if (await ShouldWriteAuditLogAsync(_auditingManager.Current!.Log, context, hasError))
                {
                    if (_unitOfWorkManager.Current != null)
                    {
                        try
                        {
                            await _unitOfWorkManager.Current.SaveChangesAsync();
                        }
                        catch (Exception ex)
                        {
                            if (!_auditingManager.Current!.Log.Exceptions.Contains(ex))
                            {
                                _auditingManager.Current!.Log.Exceptions.Add(ex);
                            }
                        }
                    }

                    await saveHandle.SaveAsync();
                }
            }
        }
    }

    protected virtual bool IsIgnoredUrl(IOwinContext context)
    {
        var path = context.Request.Path.Value;
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        return _aspNetAuditingOptions.IgnoredUrls.Any(url =>
            !string.IsNullOrEmpty(url) &&
            path!.StartsWith(url, StringComparison.OrdinalIgnoreCase)
        );
    }

    protected virtual async Task<bool> ShouldWriteAuditLogAsync(
        AuditLogInfo auditLogInfo,
        IOwinContext context,
        bool hasError)
    {
        foreach (var selector in _auditingOptions.AlwaysLogSelectors)
        {
            if (await selector(auditLogInfo))
            {
                return true;
            }
        }

        if (_auditingOptions.AlwaysLogOnException && hasError)
        {
            return true;
        }

        if (!_auditingOptions.IsEnabledForAnonymousUsers && !_currentUser.IsAuthenticated)
        {
            return false;
        }

        if (!_auditingOptions.IsEnabledForGetRequests && IsSafeHttpMethod(context.Request.Method))
        {
            return false;
        }

        return true;
    }

    protected virtual bool IsSafeHttpMethod(string? httpMethod)
    {
        return string.Equals(httpMethod, "GET", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(httpMethod, "HEAD", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(httpMethod, "QUERY", StringComparison.OrdinalIgnoreCase);
    }
}
