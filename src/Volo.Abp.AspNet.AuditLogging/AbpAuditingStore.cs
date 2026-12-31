using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volo.Abp.Auditing;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Volo.Abp.AuditLogging;

public class AbpAuditingStore : IAuditingStore
{
    private static readonly Regex SensitiveValueRegex = new Regex(
        "(\"[^\"]*(?:password|secret|token|code)[^\"]*\"\\s*:\\s*)\"[^\"]*\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    protected IRepository<AuditLog, Guid> AuditLogRepository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected IUnitOfWorkManager UnitOfWorkManager { get; }

    public AbpAuditingStore(
        IRepository<AuditLog, Guid> auditLogRepository,
        IGuidGenerator guidGenerator,
        IUnitOfWorkManager unitOfWorkManager
    )
    {
        AuditLogRepository = Check.NotNull(auditLogRepository, nameof(auditLogRepository));
        GuidGenerator = Check.NotNull(guidGenerator, nameof(guidGenerator));
        UnitOfWorkManager = Check.NotNull(unitOfWorkManager, nameof(unitOfWorkManager));
    }

    public virtual async Task SaveAsync(AuditLogInfo auditInfo)
    {
        Check.NotNull(auditInfo, nameof(auditInfo));

        var auditLogId = GuidGenerator.Create();

        var actions = (auditInfo.Actions ?? new List<AuditLogActionInfo>())
            .Select(action =>
            {
                var copy = new AuditLogActionInfo
                {
                    ServiceName = action.ServiceName,
                    MethodName = action.MethodName,
                    Parameters = RedactSensitiveValues(action.Parameters),
                    ExecutionTime = action.ExecutionTime,
                    ExecutionDuration = action.ExecutionDuration
                };

                if (action.ExtraProperties != null)
                {
                    foreach (var pair in action.ExtraProperties)
                    {
                        copy.ExtraProperties[pair.Key] = pair.Value;
                    }
                }

                return new AuditLogAction(GuidGenerator.Create(), auditLogId, copy, auditInfo.TenantId);
            })
            .ToList();

        var entityChanges = (auditInfo.EntityChanges ?? new List<EntityChangeInfo>())
            .Select(entityChange => new EntityChange(
                GuidGenerator,
                auditLogId,
                entityChange,
                auditInfo.TenantId
            ))
            .ToList();

        var exceptions = auditInfo.Exceptions == null || auditInfo.Exceptions.Count == 0
            ? string.Empty
            : string.Join(
                Environment.NewLine,
                auditInfo.Exceptions.Select(exception => exception.ToString())
            );

        var comments = auditInfo.Comments == null || auditInfo.Comments.Count == 0
            ? string.Empty
            : string.Join(Environment.NewLine, auditInfo.Comments);

        var extraProperties = new ExtraPropertyDictionary();
        if (auditInfo.ExtraProperties != null)
        {
            foreach (var pair in auditInfo.ExtraProperties)
            {
                extraProperties[pair.Key] = pair.Value;
            }
        }

        var auditLog = new AuditLog(
            auditLogId,
            auditInfo.ApplicationName ?? string.Empty,
            auditInfo.TenantId,
            auditInfo.TenantName ?? string.Empty,
            auditInfo.UserId,
            auditInfo.UserName ?? string.Empty,
            auditInfo.ExecutionTime,
            auditInfo.ExecutionDuration,
            auditInfo.ClientIpAddress ?? string.Empty,
            auditInfo.ClientName ?? string.Empty,
            auditInfo.ClientId ?? string.Empty,
            auditInfo.CorrelationId ?? string.Empty,
            auditInfo.BrowserInfo ?? string.Empty,
            auditInfo.HttpMethod ?? string.Empty,
            auditInfo.Url ?? string.Empty,
            auditInfo.HttpStatusCode,
            auditInfo.ImpersonatorUserId,
            auditInfo.ImpersonatorUserName ?? string.Empty,
            auditInfo.ImpersonatorTenantId,
            auditInfo.ImpersonatorTenantName ?? string.Empty,
            extraProperties,
            entityChanges,
            actions,
            exceptions,
            comments
        );

        using (
            var uow = UnitOfWorkManager.Begin(
                new AbpUnitOfWorkOptions { IsTransactional = true },
                requiresNew: true
            )
        )
        {
            await AuditLogRepository.InsertAsync(auditLog, autoSave: true);
            await uow.CompleteAsync();
        }
    }

    protected virtual string RedactSensitiveValues(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return SensitiveValueRegex.Replace(value!, "$1\"***\"");
    }
}
