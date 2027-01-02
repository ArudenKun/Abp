using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using StandardSample.Localization;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.TenantManagement;

namespace StandardSample.Controllers;

public class TenantEditModalModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ConcurrencyStamp { get; set; } = string.Empty;
}

public class TenantConnectionStringModalModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DefaultConnectionString { get; set; } = string.Empty;
}

[AbpMvcAuthorize(TenantManagementPermissions.Tenants.Default)]
public class TenantsController : AbpController
{
    private readonly ITenantAppService _tenantAppService;

    public TenantsController(ITenantAppService tenantAppService)
    {
        LocalizationResource = typeof(StandardSampleResource);
        _tenantAppService = Check.NotNull(tenantAppService, nameof(tenantAppService));
    }

    [HttpGet]
    public virtual ActionResult Index()
    {
        return View();
    }

    [HttpGet]
    [AbpMvcAuthorize(TenantManagementPermissions.Tenants.Create)]
    public virtual ActionResult CreateModal()
    {
        return PartialView("CreateModal", new TenantCreateDto());
    }

    [HttpGet]
    [AbpMvcAuthorize(TenantManagementPermissions.Tenants.Update)]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var tenant = await _tenantAppService.GetAsync(id);
        return PartialView(
            "EditModal",
            new TenantEditModalModel
            {
                Id = tenant.Id,
                Name = tenant.Name,
                ConcurrencyStamp = tenant.ConcurrencyStamp
            }
        );
    }

    [HttpGet]
    [AbpMvcAuthorize(TenantManagementPermissions.Tenants.ManageConnectionStrings)]
    public virtual async Task<ActionResult> ConnectionStringModal(Guid id)
    {
        var tenant = await _tenantAppService.GetAsync(id);
        return PartialView(
            "ConnectionStringModal",
            new TenantConnectionStringModalModel
            {
                Id = tenant.Id,
                Name = tenant.Name,
                DefaultConnectionString =
                    await _tenantAppService.GetDefaultConnectionStringAsync(id)
            }
        );
    }
}
