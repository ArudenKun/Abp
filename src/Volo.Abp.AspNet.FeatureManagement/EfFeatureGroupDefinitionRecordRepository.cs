using System;
using System.Data.Entity;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Volo.Abp.FeatureManagement;

public class EfFeatureGroupDefinitionRecordRepository<TDbContext> :
    EfRepository<TDbContext, FeatureGroupDefinitionRecord, Guid>,
    IFeatureGroupDefinitionRecordRepository
    where TDbContext : DbContext
{
    public EfFeatureGroupDefinitionRecordRepository(IDbContextProvider<TDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
