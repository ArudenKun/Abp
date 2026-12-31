using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Jobs;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.BackgroundJobs;

namespace Abp.AspNet.SampleApp.Controllers;

public class EnqueueBookReportModel
{
    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }
}

[AbpMvcAuthorize("AbpIdentity.Users")]
public class JobsController : AbpController
{
    private readonly IBackgroundJobManager _backgroundJobManager;
    private readonly BookStatisticsStore _statisticsStore;

    public JobsController(
        IBackgroundJobManager backgroundJobManager,
        BookStatisticsStore statisticsStore
    )
    {
        _backgroundJobManager = backgroundJobManager;
        _statisticsStore = statisticsStore;
    }

    [HttpGet]
    public virtual ActionResult Index()
    {
        return View(_statisticsStore.GetSnapshot());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> Enqueue(EnqueueBookReportModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please enter a valid email address or leave the email field empty.";
            return RedirectToAction(nameof(Index));
        }

        var jobId = await _backgroundJobManager.EnqueueAsync(
            new BookReportJobArgs { Email = model.Email }
        );

        TempData["SuccessMessage"] = string.IsNullOrWhiteSpace(model.Email)
            ? $"Book report job enqueued (job id: {jobId}). It will be processed by Hangfire."
            : $"Book report job enqueued (job id: {jobId}). The report will be sent to {model.Email}.";

        return RedirectToAction(nameof(Index));
    }
}
