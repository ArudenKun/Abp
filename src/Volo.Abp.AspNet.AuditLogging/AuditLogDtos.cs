using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;

namespace Volo.Abp.AuditLogging;

public class GetAuditLogListInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }

    public DateTime? StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public string? UserName { get; set; }

    public string? HttpMethod { get; set; }

    public string? Url { get; set; }

    public int? HttpStatusCode { get; set; }

    public bool? HasException { get; set; }
}

public class AuditLogDto
{
    public Guid Id { get; set; }

    public string? ApplicationName { get; set; }

    public Guid? UserId { get; set; }

    public string? UserName { get; set; }

    public DateTime ExecutionTime { get; set; }

    public int ExecutionDuration { get; set; }

    public string? ClientIpAddress { get; set; }

    public string? ClientName { get; set; }

    public string? BrowserInfo { get; set; }

    public string? HttpMethod { get; set; }

    public string? Url { get; set; }

    public int? HttpStatusCode { get; set; }

    public bool HasException { get; set; }

    public int ActionCount { get; set; }

    public int EntityChangeCount { get; set; }
}

public class AuditLogDetailDto : AuditLogDto
{
    public string? Exceptions { get; set; }

    public string? Comments { get; set; }

    public List<AuditLogActionDto> Actions { get; set; } = new List<AuditLogActionDto>();

    public List<AuditLogEntityChangeDto> EntityChanges { get; set; } = new List<AuditLogEntityChangeDto>();
}

public class AuditLogActionDto
{
    public string? ServiceName { get; set; }

    public string? MethodName { get; set; }

    public string? Parameters { get; set; }

    public DateTime ExecutionTime { get; set; }

    public int ExecutionDuration { get; set; }
}

public class AuditLogEntityChangeDto
{
    public DateTime ChangeTime { get; set; }

    public string? ChangeType { get; set; }

    public string? EntityId { get; set; }

    public string? EntityTypeFullName { get; set; }

    public List<AuditLogEntityPropertyChangeDto> PropertyChanges { get; set; } = new List<AuditLogEntityPropertyChangeDto>();
}

public class AuditLogEntityPropertyChangeDto
{
    public string? PropertyName { get; set; }

    public string? PropertyTypeFullName { get; set; }

    public string? OriginalValue { get; set; }

    public string? NewValue { get; set; }
}

public interface IAuditLogAppService
{
    Task<PagedResultDto<AuditLogDto>> GetListAsync(GetAuditLogListInput input);

    Task<AuditLogDetailDto> GetAsync(Guid id);
}
