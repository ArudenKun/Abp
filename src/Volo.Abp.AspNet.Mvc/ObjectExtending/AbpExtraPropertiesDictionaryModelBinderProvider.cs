using System;
using System.Web.Mvc;
using Volo.Abp.Data;

namespace Volo.Abp.AspNet.Mvc.ObjectExtending;

/// <summary>
/// MVC 5 model binder provider for <see cref="ExtraPropertyDictionary"/> properties.
/// </summary>
public class AbpExtraPropertiesDictionaryModelBinderProvider : IModelBinderProvider
{
    private readonly IModelBinder _binder = new AbpExtraPropertiesDictionaryModelBinder();

    public IModelBinder? GetBinder(Type modelType)
    {
        return modelType == typeof(ExtraPropertyDictionary) ? _binder : null;
    }
}
