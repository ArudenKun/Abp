using System;
using Volo.Abp.Domain.Repositories;

namespace Abp.AspNet.SampleApp.Authors;

public interface IAuthorRepository : IRepository<Author, Guid>
{
}
