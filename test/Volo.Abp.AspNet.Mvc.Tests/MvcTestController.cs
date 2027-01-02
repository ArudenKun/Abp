using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp;
using Volo.Abp.Content;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Security.AntiForgery;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Features;
using Volo.Abp.GlobalFeatures;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ValidationInput
{
    [Required]
    public string? Name { get; set; }
}

internal sealed class NoOpView : IView
{
    public static NoOpView Instance { get; } = new NoOpView();

    public void Render(ViewContext viewContext, System.IO.TextWriter writer)
    {
    }
}

public class ExtensibleTestInput : Volo.Abp.ObjectExtending.ExtensibleObject
{
}

public class ExtensibleValidationInput : Volo.Abp.ObjectExtending.ExtensibleObject
{
}

public class MvcTestController : AbpController
{
    private readonly ScopedTestDependency _scopedDependency;
    private readonly TestState _state;

    public bool IsDisposed { get; private set; }

    public MvcTestController(ScopedTestDependency scopedDependency, TestState state)
    {
        _scopedDependency = scopedDependency;
        _state = state;
        _state.ScopedDependency = scopedDependency;
    }

    [HttpPost]
    public ContentResult AntiForgeryPost()
    {
        _state.ActionExecuted = true;
        return Content("posted");
    }

    [HttpPost]
    [DisableAbpAntiForgeryTokenValidation]
    public ContentResult AntiForgeryDisabledPost()
    {
        _state.ActionExecuted = true;
        return Content("disabled");
    }

    [HttpGet]
    [ValidateAbpAntiForgeryToken]
    public ContentResult AntiForgeryForcedGet()
    {
        _state.ActionExecuted = true;
        return Content("forced");
    }

    public ContentResult Simple()
    {
        _state.ActionExecuted = true;
        return Content("simple");
    }

    [HttpGet]
    public IRemoteStreamContent RemoteFile()
    {
        _state.ActionExecuted = true;
        return new RemoteStreamContent(
            new MemoryStream(Encoding.UTF8.GetBytes("remote-file-bytes")),
            "Report.txt",
            "text/plain"
        );
    }

    [HttpGet]
    public Task<IRemoteStreamContent> AsyncRemoteFile()
    {
        _state.ActionExecuted = true;
        return Task.FromResult<IRemoteStreamContent>(
            new RemoteStreamContent(
                new MemoryStream(Encoding.UTF8.GetBytes("async-remote-file-bytes")),
                "AsyncReport.txt",
                "text/plain"
            )
        );
    }

    public ContentResult LocalizationUrls()
    {
        _state.ActionExecuted = true;
        return Content(string.Join(
            "|",
            Url.Action("Simple", "MvcTest"),
            Url.Action("Index", "Home"),
            Url.Action("Simple"),
            Url.Action("Simple", new { id = 7 })
        ));
    }

    public ContentResult AlertsProbe()
    {
        _state.ActionExecuted = true;
        Alerts.Success("Saved", "Title");
        Alerts.Warning("Careful", dismissible: false);
        return Content(Alerts.Count.ToString(CultureInfo.InvariantCulture));
    }

    public JsonResult JsonData()
    {
        _state.ActionExecuted = true;
        return Json(new { Name = "Alice", Age = 30 });
    }

    public JsonResult ExplicitWrappedJson()
    {
        return AbpJson(new { value = 42 }, wrapResult: true);
    }

    public JsonResult ExplicitUnwrappedJson()
    {
        return AbpJson(new { value = 42 }, wrapResult: false);
    }

    public JsonResult ExplicitCamelDisabledJson()
    {
        return AbpJson(new { PascalName = "value" }, wrapResult: false, camelCase: false);
    }

    public ActionResult Throw()
    {
        _state.ActionExecuted = true;
        throw new InvalidOperationException("boom");
    }

    public ActionResult ThrowUserFriendly()
    {
        _state.ActionExecuted = true;
        throw new UserFriendlyException("Friendly page error", "42", "Friendly details");
    }

    public ActionResult ThrowEntityNotFoundView()
    {
        _state.ActionExecuted = true;
        throw new EntityNotFoundException(typeof(object), 42);
    }

    public ActionResult NotFoundPage()
    {
        _state.ActionExecuted = true;
        return HttpNotFound();
    }

    public JsonResult ThrowJson()
    {
        _state.ActionExecuted = true;
        throw new InvalidOperationException("boom-json");
    }

    public JsonResult ThrowAuthorization()
    {
        _state.ActionExecuted = true;
        throw new AbpAuthorizationException("denied");
    }

    public JsonResult ThrowValidation()
    {
        _state.ActionExecuted = true;
        throw new AbpValidationException(
            "invalid",
            new List<ValidationResult> { new ValidationResult("bad", new[] { "name" }) }
        );
    }

    public JsonResult ThrowEntityNotFound()
    {
        _state.ActionExecuted = true;
        throw new EntityNotFoundException(typeof(object), 42);
    }

    public JsonResult ThrowUow()
    {
        _state.ActionExecuted = true;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;
        throw new InvalidOperationException("uow-boom");
    }

    public JsonResult ThrowWithoutAuditAction()
    {
        return Json(new { ok = false });
    }

    public JsonResult Required(ValidationInput input)
    {
        _state.ActionExecuted = true;
        _state.ModelName = input?.Name;
        return Json(new { input = input?.Name });
    }

    public ViewResult RequiredView(ValidationInput input)
    {
        _state.ActionExecuted = true;
        _state.ModelName = input?.Name;
        return new ViewResult { View = NoOpView.Instance };
    }

    public JsonResult Extensible(ExtensibleTestInput input)
    {
        _state.ActionExecuted = true;
        return Json(new
        {
            rank = input?.GetProperty<int>("Rank"),
            code = input?.GetProperty<string>("Code"),
            note = input?.GetProperty<string>("Note")
        });
    }

    public JsonResult ExtensibleValidation(ExtensibleValidationInput input)
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true });
    }

    [DisableValidation]
    public JsonResult DisabledValidation(ValidationInput input)
    {
        _state.ActionExecuted = true;
        _state.ModelName = input?.Name;
        return Json(new { input = input?.Name });
    }

    [AbpMvcAuthorize("Test.Permission")]
    public JsonResult PermissionJson()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true });
    }

    [AbpMvcAuthorize("Test.Permission")]
    public ContentResult PermissionContent()
    {
        _state.ActionExecuted = true;
        return Content("secret");
    }

    [AbpMvcAuthorize]
    public ContentResult AuthenticatedOnly()
    {
        _state.ActionExecuted = true;
        return Content("authenticated");
    }

    [AbpMvcAuthorize("P1", "P2")]
    public ContentResult AnyPermission()
    {
        _state.ActionExecuted = true;
        return Content("any");
    }

    [AbpMvcAuthorize("P1", "P2", RequireAllPermissions = true)]
    public ContentResult AllPermissions()
    {
        _state.ActionExecuted = true;
        return Content("all");
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    public JsonResult ModernAuthorize()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true });
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [AbpMvcAuthorize("Test.Permission")]
    public ContentResult ModernAllowAnonymous()
    {
        _state.ActionExecuted = true;
        return Content("anonymous");
    }

    [System.Web.Mvc.AllowAnonymous]
    [AbpMvcAuthorize("Test.Permission")]
    public ContentResult MvcAllowAnonymous()
    {
        _state.ActionExecuted = true;
        return Content("anonymous");
    }

    public ContentResult ContextProbe()
    {
        _state.ActionExecuted = true;
        _state.TenantId = CurrentTenant.Id;
        _state.TenantName = CurrentTenant.Name;
        _state.CultureName = CultureInfo.CurrentCulture.Name;
        _state.UICultureName = CultureInfo.CurrentUICulture.Name;
        _state.UserName = CurrentUser.UserName;
        _state.HasCurrentUnitOfWork = CurrentUnitOfWork != null;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkOptionsNull = CurrentUnitOfWork?.Options == null;
        _state.UnitOfWorkTransactional = CurrentUnitOfWork?.Options?.IsTransactional;
        _state.UnitOfWorkReserved = CurrentUnitOfWork?.IsReserved;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;
        _state.ScopedDependencyId = _scopedDependency.Id;
        return Content("probe");
    }

    public JsonResult JsonContextProbe()
    {
        _state.ActionExecuted = true;
        _state.TenantId = CurrentTenant.Id;
        _state.TenantName = CurrentTenant.Name;
        _state.CultureName = CultureInfo.CurrentCulture.Name;
        _state.UICultureName = CultureInfo.CurrentUICulture.Name;
        _state.UserName = CurrentUser.UserName;
        _state.HasCurrentUnitOfWork = CurrentUnitOfWork != null;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkOptionsNull = CurrentUnitOfWork?.Options == null;
        _state.UnitOfWorkTransactional = CurrentUnitOfWork?.Options?.IsTransactional;
        _state.UnitOfWorkReserved = CurrentUnitOfWork?.IsReserved;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;
        return Json(new
        {
            tenantId = _state.TenantId,
            tenantName = _state.TenantName,
            culture = _state.CultureName,
            uiCulture = _state.UICultureName
        });
    }

    public async Task<JsonResult> AsyncContextProbe()
    {
        await Task.Yield();

        _state.ActionExecuted = true;
        _state.HasCurrentUnitOfWork = CurrentUnitOfWork != null;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkTransactional = CurrentUnitOfWork?.Options?.IsTransactional;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;

        return Json(new
        {
            hasUnitOfWork = _state.HasCurrentUnitOfWork,
            reserved = _state.UnitOfWorkReservationName == UnitOfWork.UnitOfWorkReservationName
        });
    }

    [UnitOfWork(true)]
    public ContentResult UowTransactionalProbe()
    {
        _state.ActionExecuted = true;
        _state.HasCurrentUnitOfWork = CurrentUnitOfWork != null;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkTransactional = CurrentUnitOfWork?.Options?.IsTransactional;
        _state.UnitOfWorkReserved = CurrentUnitOfWork?.IsReserved;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;
        return Content("uow");
    }

    [UnitOfWork(IsDisabled = true)]
    public ContentResult UowDisabledProbe()
    {
        _state.ActionExecuted = true;
        _state.HasCurrentUnitOfWork = CurrentUnitOfWork != null;
        _state.CapturedUnitOfWork = CurrentUnitOfWork;
        _state.UnitOfWorkOptionsNull = CurrentUnitOfWork?.Options == null;
        _state.UnitOfWorkReservationName = CurrentUnitOfWork?.ReservationName;
        return Content("uow-disabled");
    }

    [DisableAuditing]
    public ContentResult DisabledAudit()
    {
        _state.ActionExecuted = true;
        return Content("no-audit");
    }

    public async Task<ActionResult> AsyncJson()
    {
        await Task.Yield();
        _state.ActionExecuted = true;
        return Json(new { asyncValue = true });
    }

    public async Task<ContentResult> AppUrlProbe()
    {
        _state.ActionExecuted = true;
        var url = await GetAbsoluteActionUrlAsync("Simple", "MvcTest");
        return Content(url ?? string.Empty);
    }

    [RequiresFeature("Test.Feature")]
    public JsonResult FeatureProtected()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true }, JsonRequestBehavior.AllowGet);
    }

    [RequiresFeature("Test.Feature.A", "Test.Feature.B")]
    public JsonResult FeatureAny()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true }, JsonRequestBehavior.AllowGet);
    }

    [RequiresFeature("Test.Feature.A", "Test.Feature.B", RequiresAll = true)]
    public JsonResult FeatureAll()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true }, JsonRequestBehavior.AllowGet);
    }

    protected override void Dispose(bool disposing)
    {
        IsDisposed = true;
        base.Dispose(disposing);
    }
}

[AbpMvcAuthorize("Class.Permission")]
public class AuthorizedClassController : AbpController
{
    private readonly TestState _state;

    public AuthorizedClassController(TestState state)
    {
        _state = state;
    }

    public ContentResult Index()
    {
        _state.ActionExecuted = true;
        return Content("class-authorized");
    }

    [System.Web.Mvc.AllowAnonymous]
    public ContentResult Public()
    {
        _state.ActionExecuted = true;
        return Content("public");
    }
}

[RequiresFeature("Test.ClassFeature")]
public class FeatureGatedController : AbpController
{
    private readonly TestState _state;

    public FeatureGatedController(TestState state)
    {
        _state = state;
    }

    public JsonResult Feature()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true }, JsonRequestBehavior.AllowGet);
    }
}

[RequiresGlobalFeature("Test.GlobalClassFeature")]
public class GlobalFeatureGatedController : AbpController
{
    private readonly TestState _state;

    public GlobalFeatureGatedController(TestState state)
    {
        _state = state;
    }

    public JsonResult Feature()
    {
        _state.ActionExecuted = true;
        return Json(new { ok = true }, JsonRequestBehavior.AllowGet);
    }
}

[DisableValidation]
public class ValidationDisabledController : AbpController
{
    private readonly TestState _state;

    public ValidationDisabledController(TestState state)
    {
        _state = state;
    }

    public JsonResult Required(ValidationInput input)
    {
        _state.ActionExecuted = true;
        _state.ModelName = input?.Name;
        return Json(new { input = input?.Name });
    }
}

public class PlainMvcController : Controller
{
    private readonly TestState _state;

    public PlainMvcController(TestState state)
    {
        _state = state;
    }

    public ContentResult Simple()
    {
        _state.ActionExecuted = true;
        return Content("plain");
    }

    public JsonResult Required(ValidationInput input)
    {
        _state.ActionExecuted = true;
        _state.ModelName = input?.Name;
        return Json(new { input = input?.Name });
    }
}
