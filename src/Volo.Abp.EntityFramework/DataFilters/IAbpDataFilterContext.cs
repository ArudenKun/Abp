using System;

namespace Volo.Abp.EntityFramework.DataFilters;

internal interface IAbpDataFilterContext
{
    Guid? CurrentTenantId { get; }

    bool IsDataFilterEnabled<TFilter>()
        where TFilter : class;
}
