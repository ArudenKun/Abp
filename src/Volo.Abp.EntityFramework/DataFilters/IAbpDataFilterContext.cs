namespace Volo.Abp.EntityFramework.DataFilters;

internal interface IAbpDataFilterContext
{
    bool IsDataFilterEnabled<TFilter>()
        where TFilter : class;
}
