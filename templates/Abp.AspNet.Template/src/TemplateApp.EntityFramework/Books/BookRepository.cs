using System;
using TemplateApp.Books;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace TemplateApp.Books;

public class BookRepository : EfRepository<TemplatePrefixDbContext, Book, Guid>, IBookRepository
{
    public BookRepository(IDbContextProvider<TemplatePrefixDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
