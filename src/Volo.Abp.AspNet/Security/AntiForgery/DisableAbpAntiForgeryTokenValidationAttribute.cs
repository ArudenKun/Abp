using System;

namespace Volo.Abp.AspNet.Security.AntiForgery;

/// <summary>
/// Disables anti-forgery validation for the decorated controller or action.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Method)]
public class DisableAbpAntiForgeryTokenValidationAttribute : Attribute
{
}
