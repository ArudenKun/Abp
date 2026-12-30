using System;

namespace Volo.Abp.AspNet.WebApi.Authorization;

/// <summary>
/// Legacy-compatible authorization attribute for ABP Web API 2 controllers and actions.
/// Modern <c>[Authorize]</c> attributes implementing <c>IAuthorizeData</c> are also supported.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AbpApiAuthorizeAttribute : Attribute
{
    public string[] Permissions { get; }

    public bool RequireAllPermissions { get; set; }

    public AbpApiAuthorizeAttribute(params string[] permissions)
    {
        Permissions = permissions ?? Array.Empty<string>();
    }
}
