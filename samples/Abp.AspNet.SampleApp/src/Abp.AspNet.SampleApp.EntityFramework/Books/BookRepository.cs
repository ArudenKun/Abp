using System;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace Abp.AspNet.SampleApp.Books;

public class BookRepository : EfRepository<SampleDbContext, Book, Guid>, IBookRepository
{
    public BookRepository(IDbContextProvider<SampleDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
