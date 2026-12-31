using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.Identity;

namespace Abp.AspNet.SampleApp.Controllers;

[AbpMvcAuthorize("AbpIdentity.Roles")]
public class RolesController : AbpController
{
    private readonly IIdentityRoleAppService _roleAppService;

    public RolesController(IIdentityRoleAppService roleAppService)
    {
        _roleAppService = roleAppService;
    }

    public virtual ActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public virtual ActionResult CreateModal()
    {
        return PartialView("CreateModal", new RoleModalModel());
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var role = await _roleAppService.GetAsync(id);
        return PartialView("EditModal", new RoleModalModel { Role = role });
    }
}
