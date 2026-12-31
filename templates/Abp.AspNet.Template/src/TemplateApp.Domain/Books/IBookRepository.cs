using System;
using Volo.Abp.Domain.Repositories;

namespace TemplateApp.Books;

public interface IBookRepository : IRepository<Book, Guid>
{
}
