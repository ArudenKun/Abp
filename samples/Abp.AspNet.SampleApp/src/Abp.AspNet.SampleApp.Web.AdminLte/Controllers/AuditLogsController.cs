using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AuditLogging;

namespace Abp.AspNet.SampleApp.Controllers;

public class AuditLogsPageModel
{
    public GetAuditLogListInput Input { get; set; } = new GetAuditLogListInput();
    public System.Collections.Generic.List<AuditLogDto> Items { get; set; } = new System.Collections.Generic.List<AuditLogDto>();
    public long TotalCount { get; set; }
}

[AbpMvcAuthorize("AbpAuditLogging")]
public class AuditLogsController : AbpController
{
    private readonly IAuditLogAppService _auditLogAppService;

    public AuditLogsController(IAuditLogAppService auditLogAppService)
    {
        _auditLogAppService = Check.NotNull(auditLogAppService, nameof(auditLogAppService));
    }

    [HttpGet]
    public virtual async Task<ActionResult> Index(GetAuditLogListInput input)
    {
        input ??= new GetAuditLogListInput();
        input.MaxResultCount = input.MaxResultCount <= 0 ? 20 : Math.Min(input.MaxResultCount, 100);
        input.SkipCount = Math.Max(0, input.SkipCount);

        var result = await _auditLogAppService.GetListAsync(input);
        return View(new AuditLogsPageModel
        {
            Input = input,
            Items = result.Items.ToList(),
            TotalCount = result.TotalCount
        });
    }

    [HttpGet]
    public virtual async Task<ActionResult> Details(Guid id)
    {
        return View(await _auditLogAppService.GetAsync(id));
    }
}
