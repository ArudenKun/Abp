using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.Identity;

namespace Abp.AspNet.SampleApp.Controllers;

[AbpMvcAuthorize("AbpIdentity.Roles.ManagePermissions")]
public class PermissionsController : AbpController
{
    private readonly IIdentityRoleRepository _roleRepository;
    private readonly IIdentityUserRepository _userRepository;

    public PermissionsController(
        IIdentityRoleRepository roleRepository,
        IIdentityUserRepository userRepository
    )
    {
        _roleRepository = roleRepository;
        _userRepository = userRepository;
    }

    public virtual async Task<ActionResult> Index()
    {
        var roles = await _roleRepository.GetListAsync(maxResultCount: int.MaxValue);
        var users = await _userRepository.GetListAsync(maxResultCount: int.MaxValue);

        return View(
            new PermissionsPageModel
            {
                Roles = roles
                    .OrderBy(role => role.Name)
                    .Select(role => new PermissionProviderOption
                    {
                        Key = role.Name,
                        DisplayName = role.Name
                    })
                    .ToList(),
                Users = users
                    .OrderBy(user => user.UserName)
                    .Select(user => new PermissionProviderOption
                    {
                        Key = user.Id.ToString(),
                        DisplayName = user.UserName + " (" + user.Email + ")"
                    })
                    .ToList()
            }
        );
    }
}
