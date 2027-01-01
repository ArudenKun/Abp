using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.Owin;
using Serilog.Context;
using Serilog.Core;
using Serilog.Core.Enrichers;
using Volo.Abp.Clients;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Tracing;
using Volo.Abp.Users;

namespace Volo.Abp.AspNetCore.Serilog;

/// <summary>
/// Pushes the current tenant, user, client and correlation identifiers into Serilog's
/// <see cref="LogContext"/> for the duration of an OWIN request.
/// Mirrors modern ABP's <c>AbpSerilogMiddleware</c>.
/// </summary>
public class AbpSerilogMiddleware
{
    private readonly ICurrentClient _currentClient;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICorrelationIdProvider _correlationIdProvider;
    private readonly AbpAspNetCoreSerilogOptions _options;

    public AbpSerilogMiddleware(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICurrentClient currentClient,
        ICorrelationIdProvider correlationIdProvider,
        IOptions<AbpAspNetCoreSerilogOptions> options)
    {
        _currentTenant = Check.NotNull(currentTenant, nameof(currentTenant));
        _currentUser = Check.NotNull(currentUser, nameof(currentUser));
        _currentClient = Check.NotNull(currentClient, nameof(currentClient));
        _correlationIdProvider = Check.NotNull(
            correlationIdProvider,
            nameof(correlationIdProvider)
        );
        _options = Check.NotNull(options, nameof(options)).Value;
    }

    public virtual async Task InvokeAsync(IOwinContext context, System.Func<Task> next)
    {
        Check.NotNull(context, nameof(context));
        Check.NotNull(next, nameof(next));

        var enrichers = new List<ILogEventEnricher>();

        if (_currentTenant.Id != null)
        {
            enrichers.Add(
                new PropertyEnricher(
                    _options.EnricherPropertyNames.TenantId,
                    _currentTenant.Id
                )
            );
        }

        if (_currentUser.Id != null)
        {
            enrichers.Add(
                new PropertyEnricher(
                    _options.EnricherPropertyNames.UserId,
                    _currentUser.Id
                )
            );
        }

        if (!string.IsNullOrWhiteSpace(_currentClient.Id))
        {
            enrichers.Add(
                new PropertyEnricher(
                    _options.EnricherPropertyNames.ClientId,
                    _currentClient.Id
                )
            );
        }

        var correlationId = _correlationIdProvider.Get();
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            enrichers.Add(
                new PropertyEnricher(
                    _options.EnricherPropertyNames.CorrelationId,
                    correlationId
                )
            );
        }

        using (LogContext.Push(enrichers.ToArray()))
        {
            await next();
        }
    }
}
