using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Abp.AspNet.SampleApp.Authors;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
[MapExtraProperties]
public partial class AuthorToAuthorDtoMapper : MapperBase<Author, AuthorDto>
{
    public override partial AuthorDto Map(Author source);

    public override partial void Map(Author source, AuthorDto destination);
}
