using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;

namespace Volo.Abp.AuditLogging;

[Authorize(AuditLoggingPermissions.AuditLogs)]
public class AuditLogAppService : ApplicationService, IAuditLogAppService
{
    protected IRepository<AuditLog, Guid> AuditLogRepository { get; }

    public AuditLogAppService(IRepository<AuditLog, Guid> auditLogRepository)
    {
        AuditLogRepository = Check.NotNull(auditLogRepository, nameof(auditLogRepository));
    }

    public virtual async Task<PagedResultDto<AuditLogDto>> GetListAsync(GetAuditLogListInput input)
    {
        input ??= new GetAuditLogListInput();

        var query = await AuditLogRepository.GetQueryableAsync();
        query = ApplyFilters(query, input);

        var totalCount = await query.LongCountAsync();

        var maxResultCount = input.MaxResultCount <= 0 ? 10 : Math.Min(input.MaxResultCount, 1000);
        var skipCount = Math.Max(0, input.SkipCount);

        var items = await query
            .OrderByDescending(log => log.ExecutionTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync();

        return new PagedResultDto<AuditLogDto>(
            totalCount,
            items.Select(MapToDto).ToList()
        );
    }

    public virtual async Task<AuditLogDetailDto> GetAsync(Guid id)
    {
        var query = await AuditLogRepository.GetQueryableAsync();
        var log = await query
            .Include(x => x.Actions)
            .Include(x => x.EntityChanges.Select(change => change.PropertyChanges))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (log == null)
        {
            throw new EntityNotFoundException(typeof(AuditLog), id);
        }

        return MapToDetailDto(log);
    }

    protected virtual IQueryable<AuditLog> ApplyFilters(
        IQueryable<AuditLog> query,
        GetAuditLogListInput input
    )
    {
        if (input.StartTime.HasValue)
        {
            query = query.Where(log => log.ExecutionTime >= input.StartTime.Value);
        }

        if (input.EndTime.HasValue)
        {
            query = query.Where(log => log.ExecutionTime <= input.EndTime.Value);
        }

        if (!string.IsNullOrWhiteSpace(input.UserName))
        {
            var userName = input.UserName!.Trim();
            query = query.Where(log => log.UserName.Contains(userName));
        }

        if (!string.IsNullOrWhiteSpace(input.HttpMethod))
        {
            var method = input.HttpMethod!.Trim();
            query = query.Where(log => log.HttpMethod == method);
        }

        if (!string.IsNullOrWhiteSpace(input.Url))
        {
            var url = input.Url!.Trim();
            query = query.Where(log => log.Url.Contains(url));
        }

        if (input.HttpStatusCode.HasValue)
        {
            query = query.Where(log => log.HttpStatusCode == input.HttpStatusCode.Value);
        }

        if (input.HasException.HasValue)
        {
            query = input.HasException.Value
                ? query.Where(log => log.Exceptions != null && log.Exceptions != "")
                : query.Where(log => log.Exceptions == null || log.Exceptions == "");
        }

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var filter = input.Filter!.Trim();
            query = query.Where(log =>
                log.UserName.Contains(filter) ||
                log.Url.Contains(filter) ||
                log.HttpMethod.Contains(filter) ||
                log.ApplicationName.Contains(filter)
            );
        }

        return query;
    }

    protected virtual AuditLogDto MapToDto(AuditLog log)
    {
        return new AuditLogDto
        {
            Id = log.Id,
            ApplicationName = log.ApplicationName,
            UserId = log.UserId,
            UserName = log.UserName,
            ExecutionTime = log.ExecutionTime,
            ExecutionDuration = log.ExecutionDuration,
            ClientIpAddress = log.ClientIpAddress,
            ClientName = log.ClientName,
            BrowserInfo = log.BrowserInfo,
            HttpMethod = log.HttpMethod,
            Url = log.Url,
            HttpStatusCode = log.HttpStatusCode,
            HasException = !string.IsNullOrWhiteSpace(log.Exceptions),
            ActionCount = log.Actions?.Count ?? 0,
            EntityChangeCount = log.EntityChanges?.Count ?? 0
        };
    }

    protected virtual AuditLogDetailDto MapToDetailDto(AuditLog log)
    {
        return new AuditLogDetailDto
        {
            Id = log.Id,
            ApplicationName = log.ApplicationName,
            UserId = log.UserId,
            UserName = log.UserName,
            ExecutionTime = log.ExecutionTime,
            ExecutionDuration = log.ExecutionDuration,
            ClientIpAddress = log.ClientIpAddress,
            ClientName = log.ClientName,
            BrowserInfo = log.BrowserInfo,
            HttpMethod = log.HttpMethod,
            Url = log.Url,
            HttpStatusCode = log.HttpStatusCode,
            Exceptions = log.Exceptions,
            Comments = log.Comments,
            ActionCount = log.Actions?.Count ?? 0,
            EntityChangeCount = log.EntityChanges?.Count ?? 0,
            HasException = !string.IsNullOrWhiteSpace(log.Exceptions),
            Actions = (log.Actions ?? Array.Empty<AuditLogAction>())
                .OrderBy(action => action.ExecutionTime)
                .Select(action => new AuditLogActionDto
                {
                    ServiceName = action.ServiceName,
                    MethodName = action.MethodName,
                    Parameters = action.Parameters,
                    ExecutionTime = action.ExecutionTime,
                    ExecutionDuration = action.ExecutionDuration
                })
                .ToList(),
            EntityChanges = (log.EntityChanges ?? Array.Empty<EntityChange>())
                .OrderBy(change => change.ChangeTime)
                .Select(change => new AuditLogEntityChangeDto
                {
                    ChangeTime = change.ChangeTime,
                    ChangeType = change.ChangeType.ToString(),
                    EntityId = change.EntityId,
                    EntityTypeFullName = change.EntityTypeFullName,
                    PropertyChanges = (change.PropertyChanges ?? Array.Empty<EntityPropertyChange>())
                        .Select(property => new AuditLogEntityPropertyChangeDto
                        {
                            PropertyName = property.PropertyName,
                            PropertyTypeFullName = property.PropertyTypeFullName,
                            OriginalValue = property.OriginalValue,
                            NewValue = property.NewValue
                        })
                        .ToList()
                })
                .ToList()
        };
    }
}
