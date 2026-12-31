using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.Identity;

namespace Abp.AspNet.SampleApp.Controllers;

[AbpMvcAuthorize("AbpIdentity.Users")]
public class UsersController : AbpController
{
    private readonly IIdentityUserAppService _userAppService;
    private readonly IIdentityRoleRepository _roleRepository;

    public UsersController(
        IIdentityUserAppService userAppService,
        IIdentityRoleRepository roleRepository
    )
    {
        _userAppService = userAppService;
        _roleRepository = roleRepository;
    }

    public virtual ActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public virtual async Task<ActionResult> CreateModal()
    {
        return PartialView(
            "CreateModal",
            new UserModalModel
            {
                Roles = await GetRolesAsync()
            }
        );
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var user = await _userAppService.GetAsync(id);
        var userRoles = await _userAppService.GetRolesAsync(id);

        return PartialView(
            "EditModal",
            new UserModalModel
            {
                User = user,
                Roles = await GetRolesAsync(),
                SelectedRoleNames = userRoles.Items.Select(role => role.Name).ToList()
            }
        );
    }

    private async Task<List<IdentityRoleDto>> GetRolesAsync()
    {
        var roles = await _roleRepository.GetListAsync(maxResultCount: int.MaxValue);
        return roles
            .OrderBy(role => role.Name)
            .Select(role => new IdentityRoleDto
            {
                Id = role.Id,
                Name = role.Name,
                IsDefault = role.IsDefault,
                IsStatic = role.IsStatic,
                IsPublic = role.IsPublic,
                ConcurrencyStamp = role.ConcurrencyStamp,
                CreationTime = role.CreationTime
            })
            .ToList();
    }
}
