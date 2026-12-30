using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.WebApi.Extensions;
using Volo.Abp.Uow;

namespace Volo.Abp.AspNet.WebApi.Uow;

/// <summary>
/// Begins/uses a unit of work for Web API 2 actions, cooperating with the OWIN reserved unit of work.
/// </summary>
public class AbpApiUowFilter : IActionFilter
{
    private readonly AbpWebApiServiceProviderAccessor _serviceProviderAccessor;

    public bool AllowMultiple => false;

    public AbpApiUowFilter(AbpWebApiServiceProviderAccessor serviceProviderAccessor)
    {
        _serviceProviderAccessor = Check.NotNull(serviceProviderAccessor, nameof(serviceProviderAccessor));
    }

    public virtual async Task<HttpResponseMessage> ExecuteActionFilterAsync(
        HttpActionContext actionContext,
        CancellationToken cancellationToken,
        Func<Task<HttpResponseMessage>> continuation)
    {
        Check.NotNull(actionContext, nameof(actionContext));
        Check.NotNull(continuation, nameof(continuation));

        var methodInfo = actionContext.ActionDescriptor.GetMethodInfoOrNull();
        if (methodInfo == null)
        {
            return await continuation();
        }

        var services = _serviceProviderAccessor.GetServiceProvider(actionContext);
        var options = services.GetRequiredService<IOptions<AbpAspNetWebApiOptions>>().Value;
        if (!options.EnableUnitOfWork)
        {
            return await continuation();
        }

        var controllerType = actionContext.ActionDescriptor.ControllerDescriptor.ControllerType;
        var effectiveMethod = controllerType != null
            ? AbpWebApiActionHelper.GetEffectiveMethodInfo(controllerType, methodInfo) ?? methodInfo
            : methodInfo;

        var unitOfWorkAttribute = UnitOfWorkHelper.GetUnitOfWorkAttributeOrNull(effectiveMethod);
        if (unitOfWorkAttribute == null && controllerType != null && controllerType != methodInfo.DeclaringType)
        {
            unitOfWorkAttribute = controllerType
                .GetCustomAttributes(true)
                .OfType<UnitOfWorkAttribute>()
                .FirstOrDefault();
        }

        if (unitOfWorkAttribute?.IsDisabled == true)
        {
            return await continuation();
        }

        var uowOptions = CreateOptions(actionContext, unitOfWorkAttribute, services);
        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();

        if (unitOfWorkManager.TryBeginReserved(UnitOfWork.UnitOfWorkReservationName, uowOptions))
        {
            var currentUow = unitOfWorkManager.Current;
            try
            {
                var response = await continuation();
                if (currentUow != null)
                {
                    await currentUow.SaveChangesAsync(cancellationToken);
                }
                return response;
            }
            catch
            {
                if (currentUow != null)
                {
                    await currentUow.RollbackAsync(cancellationToken);
                }
                throw;
            }
        }

        using var uow = unitOfWorkManager.Begin(uowOptions);
        try
        {
            var response = await continuation();
            await uow.CompleteAsync(cancellationToken);
            return response;
        }
        catch
        {
            await uow.RollbackAsync(cancellationToken);
            throw;
        }
    }

    protected virtual AbpUnitOfWorkOptions CreateOptions(
        HttpActionContext actionContext,
        UnitOfWorkAttribute? unitOfWorkAttribute,
        IServiceProvider services)
    {
        var options = new AbpUnitOfWorkOptions();
        unitOfWorkAttribute?.SetOptions(options);

        if (unitOfWorkAttribute?.IsTransactional == null)
        {
            var defaultOptions = services.GetRequiredService<IOptions<AbpUnitOfWorkDefaultOptions>>().Value;
            var method = actionContext.Request?.Method?.Method;
            var isReadOnly =
                string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(method, "QUERY", StringComparison.OrdinalIgnoreCase);

            options.IsTransactional = defaultOptions.CalculateIsTransactional(autoValue: !isReadOnly);
        }

        return options;
    }
}
