using System;
using Volo.Abp.Domain.Repositories;

namespace Abp.AspNet.SampleApp.Books;

public interface IBookRepository : IRepository<Book, Guid>
{
}
