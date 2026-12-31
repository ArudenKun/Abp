using System;

namespace Volo.Abp.AspNet.Security.AntiForgery;

/// <summary>
/// Forces anti-forgery validation for the decorated controller or action even when
/// automatic validation is disabled or the HTTP method is ignored.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Method)]
public class ValidateAbpAntiForgeryTokenAttribute : Attribute
{
}
