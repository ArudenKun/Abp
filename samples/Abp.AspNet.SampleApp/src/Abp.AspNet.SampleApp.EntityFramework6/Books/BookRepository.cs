using System;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.EntityFramework6.Repositories;
using Volo.Abp.EntityFramework6.Uow;

namespace Abp.AspNet.SampleApp.Books;

public class BookRepository : Ef6Repository<SampleDbContext, Book, Guid>, IBookRepository
{
    public BookRepository(IDbContextProvider<SampleDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
