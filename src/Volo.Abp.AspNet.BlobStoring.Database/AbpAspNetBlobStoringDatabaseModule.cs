using Volo.Abp.AspNet;
using Volo.Abp.EntityFramework;
using Volo.Abp.Modularity;

namespace Volo.Abp.BlobStoring.Database;

[DependsOn(
    typeof(AbpAspNetModule),
    typeof(AbpEntityFrameworkModule),
    typeof(BlobStoringDatabaseDomainModule)
)]
public class AbpAspNetBlobStoringDatabaseModule : AbpModule
{
}
