using System;
using System.Data.Entity;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;
using Volo.Abp.PermissionManagement;

namespace Volo.Abp.Identity.EntityFramework;

public class EfPermissionGroupDefinitionRecordRepository<TDbContext> :
    EfRepository<TDbContext, PermissionGroupDefinitionRecord, Guid>,
    IPermissionGroupDefinitionRecordRepository
    where TDbContext : DbContext
{
    public EfPermissionGroupDefinitionRecordRepository(
        IDbContextProvider<TDbContext> dbContextProvider
    )
        : base(dbContextProvider)
    {
    }
}
