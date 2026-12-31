using System;
using Volo.Abp.AspNetCore.Mvc.ApplicationConfigurations.ObjectExtending;

namespace Volo.Abp.AspNet.Mvc.ApplicationConfigurations.ObjectExtending;

public interface IExtensionPropertyAttributeDtoFactory
{
    ExtensionPropertyAttributeDto Create(Attribute attribute);
}
