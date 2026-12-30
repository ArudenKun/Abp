using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.Owin.Middleware;

/// <summary>
/// Reserves and completes a request level unit of work for each OWIN request.
/// Mirrors modern ABP's <c>AbpUnitOfWorkMiddleware</c>.
/// </summary>
public class AbpOwinUnitOfWorkMiddleware
{
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly AbpAspNetOwinOptions _owinOptions;
    private readonly AbpAspNetUnitOfWorkOptions _unitOfWorkOptions;

    public AbpOwinUnitOfWorkMiddleware(
        IUnitOfWorkManager unitOfWorkManager,
        IOptions<AbpAspNetOwinOptions> owinOptions,
        IOptions<AbpAspNetUnitOfWorkOptions> unitOfWorkOptions)
    {
        _unitOfWorkManager = unitOfWorkManager;
        _owinOptions = owinOptions.Value;
        _unitOfWorkOptions = unitOfWorkOptions.Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        if (!_owinOptions.EnableUnitOfWork || IsIgnoredUrl(context))
        {
            await next();
            return;
        }

        using (var uow = _unitOfWorkManager.Reserve(UnitOfWork.UnitOfWorkReservationName))
        {
            var completionStarted = false;

            if (ShouldCompleteOnResponseStarting(context))
            {
                context.Response.OnSendingHeaders(state =>
                {
                    if (!completionStarted &&
                        _unitOfWorkManager.Current == uow &&
                        !uow.HasActiveChildUnitOfWorks())
                    {
                        completionStarted = true;
                        AsyncHelper.RunSync(() => uow.CompleteAsync(CancellationToken.None));
                    }
                }, this);
            }

            await next();

            if (!completionStarted)
            {
                completionStarted = true;
                await uow.CompleteAsync(CancellationToken.None);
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

        return _unitOfWorkOptions.IgnoredUrls.Any(url =>
            !string.IsNullOrEmpty(url) &&
            path!.StartsWith(url, StringComparison.OrdinalIgnoreCase)
        );
    }

    protected virtual bool ShouldCompleteOnResponseStarting(IOwinContext context)
    {
        if (_unitOfWorkOptions.CompleteUnitOfWorkOnResponseStarting)
        {
            return true;
        }

        var path = context.Request.Path.Value;
        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        return _unitOfWorkOptions.CompleteUnitOfWorkOnResponseStartingUrls.Any(url =>
            !string.IsNullOrEmpty(url) &&
            path!.StartsWith(url, StringComparison.OrdinalIgnoreCase)
        );
    }
}
