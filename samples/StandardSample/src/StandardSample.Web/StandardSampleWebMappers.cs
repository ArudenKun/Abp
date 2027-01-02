using Riok.Mapperly.Abstractions;
using StandardSample.Authors;
using StandardSample.Books;
using Volo.Abp.Mapperly;

namespace StandardSample;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class StandardSampleWebMappers : MapperBase<BookDto, CreateUpdateBookDto>
{
    public override partial CreateUpdateBookDto Map(BookDto source);
    public override partial void Map(BookDto source, CreateUpdateBookDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class StandardSampleAuthorDtoToCreateUpdateAuthorDtoMapper : MapperBase<AuthorDto, CreateUpdateAuthorDto>
{
    public override partial CreateUpdateAuthorDto Map(AuthorDto source);
    public override partial void Map(AuthorDto source, CreateUpdateAuthorDto destination);
}
