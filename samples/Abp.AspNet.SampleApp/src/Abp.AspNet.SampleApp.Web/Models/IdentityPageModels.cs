using System.Collections.Generic;
using Volo.Abp.Identity;

namespace Abp.AspNet.SampleApp.Controllers;

public class UserModalModel
{
    public IdentityUserDto? User { get; set; }

    public List<IdentityRoleDto> Roles { get; set; } = new List<IdentityRoleDto>();

    public List<string> SelectedRoleNames { get; set; } = new List<string>();

    public bool IsEdit => User != null;
}

public class RoleModalModel
{
    public IdentityRoleDto? Role { get; set; }

    public bool IsEdit => Role != null;
}

public class PermissionProviderOption
{
    public string Key { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}

public class PermissionsPageModel
{
    public List<PermissionProviderOption> Roles { get; set; } = new List<PermissionProviderOption>();

    public List<PermissionProviderOption> Users { get; set; } = new List<PermissionProviderOption>();
}
