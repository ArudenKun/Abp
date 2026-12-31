using System;
using Abp.AspNet.SampleApp.Authors;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Abp.AspNet.SampleApp.Authors;

public class AuthorRepository : EfRepository<SampleDbContext, Author, Guid>, IAuthorRepository
{
    public AuthorRepository(IDbContextProvider<SampleDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
