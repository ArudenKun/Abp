using System.Diagnostics;
using System.Web;
using Volo.Abp.Auditing;

namespace Volo.Abp.AspNet.Mvc.Auditing;

/// <summary>
/// Per-action auditing state stored in <see cref="HttpContextBase.Items"/> while an action executes.
/// </summary>
public class AbpMvcAuditFilterData
{
    public Stopwatch Stopwatch { get; }

    public AuditLogInfo AuditLog { get; }

    public AuditLogActionInfo? ActionInfo { get; }

    public AbpMvcAuditFilterData(
        Stopwatch stopwatch,
        AuditLogInfo auditLog,
        AuditLogActionInfo? actionInfo)
    {
        Stopwatch = stopwatch;
        AuditLog = auditLog;
        ActionInfo = actionInfo;
    }
}
