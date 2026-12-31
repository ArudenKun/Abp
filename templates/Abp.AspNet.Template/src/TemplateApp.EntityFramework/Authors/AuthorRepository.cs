using System;
using TemplateApp.Authors;
using Volo.Abp.EntityFramework.Repositories;
using Volo.Abp.EntityFramework.Uow;

namespace TemplateApp.Authors;

public class AuthorRepository : EfRepository<TemplatePrefixDbContext, Author, Guid>, IAuthorRepository
{
    public AuthorRepository(IDbContextProvider<TemplatePrefixDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }
}
