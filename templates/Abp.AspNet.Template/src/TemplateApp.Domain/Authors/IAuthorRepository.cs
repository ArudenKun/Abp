using System;
using Volo.Abp.Domain.Repositories;

namespace TemplateApp.Authors;

public interface IAuthorRepository : IRepository<Author, Guid>
{
}
