using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp.Data;
using Volo.Abp.Domain;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.Guids;
using Volo.Abp.Json.Newtonsoft;
using Volo.Abp.Modularity;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Volo.Abp.EntityFramework;

/// <summary>
/// Entity Framework 6 integration module for Modern ABP on .NET Framework 4.8.
/// </summary>
[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(AbpUnitOfWorkModule),
    typeof(AbpDataModule),
    typeof(AbpGuidsModule),
    typeof(AbpTimingModule),
    typeof(AbpJsonNewtonsoftModule)
)]
public class AbpEntityFrameworkModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.TryAddTransient(
            typeof(IDbContextProvider<>),
            typeof(UnitOfWorkDbContextProvider<>)
        );
    }
}
