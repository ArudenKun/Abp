using System;
using System.Threading;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Extensions;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.Mvc.Uow;

/// <summary>
/// Begins/uses a unit of work for MVC actions.
/// Cooperates with the request level reserved unit of work created by the OWIN unit of work middleware:
/// when a reserved unit of work exists it is begun, saved/rolled back, and left to the middleware
/// for completion; otherwise the filter begins and completes its own unit of work.
/// </summary>
public class AbpMvcUowFilter : IActionFilter
{
    public const string UowHttpContextKey = "__AbpUnitOfWork";

    private readonly AbpMvcServiceProviderAccessor _serviceProviderAccessor;

    public AbpMvcUowFilter(AbpMvcServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = serviceProviderAccessor;
    }

    public virtual void OnActionExecuting(ActionExecutingContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        AbpMvcActionHelper.SetActionDescriptor(filterContext.HttpContext, filterContext.ActionDescriptor);

        if (filterContext.IsChildAction)
        {
            return;
        }

        var methodInfo = filterContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return;
        }

        var services = _serviceProviderAccessor.GetServiceProvider(filterContext.HttpContext);
        var mvcOptions = services.GetRequiredService<IOptions<AbpAspNetMvcOptions>>().Value;
        if (!mvcOptions.EnableUnitOfWork)
        {
            return;
        }

        var controllerType = filterContext.Controller?.GetType() ?? methodInfo.DeclaringType;
        var effectiveMethod = controllerType != null
            ? AbpMvcActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo
            : methodInfo;

        var unitOfWorkAttribute = UnitOfWorkHelper.GetUnitOfWorkAttributeOrNull(effectiveMethod);
        if (unitOfWorkAttribute == null && controllerType != null && controllerType != methodInfo.DeclaringType)
        {
            unitOfWorkAttribute = System.Linq.Enumerable.FirstOrDefault(
                System.Linq.Enumerable.OfType<UnitOfWorkAttribute>(
                    controllerType.GetCustomAttributes(true)
                )
            );
        }

        if (unitOfWorkAttribute?.IsDisabled == true)
        {
            return;
        }

        var options = CreateOptions(filterContext, unitOfWorkAttribute, services);
        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();

        if (unitOfWorkManager.TryBeginReserved(UnitOfWork.UnitOfWorkReservationName, options))
        {
            var reservedUow = unitOfWorkManager.Current;
            if (reservedUow != null)
            {
                filterContext.HttpContext.Items[UowHttpContextKey] =
                    new UnitOfWorkState(reservedUow, reserved: true);
            }

            return;
        }

        var unitOfWork = unitOfWorkManager.Begin(options);
        filterContext.HttpContext.Items[UowHttpContextKey] =
            new UnitOfWorkState(unitOfWork, reserved: false);
    }

    public virtual void OnActionExecuted(ActionExecutedContext filterContext)
    {
        Check.NotNull(filterContext, nameof(filterContext));

        if (filterContext.IsChildAction)
        {
            return;
        }

        if (filterContext.HttpContext.Items[UowHttpContextKey] is not UnitOfWorkState state)
        {
            return;
        }

        filterContext.HttpContext.Items.Remove(UowHttpContextKey);

        var succeed = filterContext.Exception == null || filterContext.ExceptionHandled;
        var cancellationToken = CancellationToken.None;

        if (state.Reserved)
        {
            var unitOfWorkManager = _serviceProviderAccessor
                .GetRequiredService<IUnitOfWorkManager>(filterContext.HttpContext);
            var currentUow = unitOfWorkManager.Current;

            if (currentUow == null)
            {
                return;
            }

            if (succeed)
            {
                try
                {
                    AsyncHelper.RunSync(() => currentUow.SaveChangesAsync(cancellationToken));
                }
                catch
                {
                    AsyncHelper.RunSync(() => currentUow.RollbackAsync(cancellationToken));
                    throw;
                }
            }
            else
            {
                AsyncHelper.RunSync(() => currentUow.RollbackAsync(cancellationToken));
            }

            return;
        }

        try
        {
            if (succeed)
            {
                AsyncHelper.RunSync(() => state.UnitOfWork.CompleteAsync(cancellationToken));
            }
            else
            {
                AsyncHelper.RunSync(() => state.UnitOfWork.RollbackAsync(cancellationToken));
            }
        }
        finally
        {
            state.UnitOfWork.Dispose();
        }
    }

    protected virtual AbpUnitOfWorkOptions CreateOptions(
        ActionExecutingContext filterContext,
        UnitOfWorkAttribute? unitOfWorkAttribute,
        IServiceProvider services)
    {
        var options = new AbpUnitOfWorkOptions();
        unitOfWorkAttribute?.SetOptions(options);

        if (unitOfWorkAttribute?.IsTransactional == null)
        {
            var defaultOptions = services.GetRequiredService<IOptions<AbpUnitOfWorkDefaultOptions>>().Value;
            var httpMethod = filterContext.HttpContext.Request?.HttpMethod;

            var isGetOrQuery =
                string.Equals(httpMethod, "GET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(httpMethod, "QUERY", StringComparison.OrdinalIgnoreCase);

            options.IsTransactional = defaultOptions.CalculateIsTransactional(
                autoValue: !isGetOrQuery
            );
        }

        return options;
    }

    private sealed class UnitOfWorkState
    {
        public IUnitOfWork UnitOfWork { get; }

        public bool Reserved { get; }

        public UnitOfWorkState(IUnitOfWork unitOfWork, bool reserved)
        {
            UnitOfWork = unitOfWork;
            Reserved = reserved;
        }
    }
}
