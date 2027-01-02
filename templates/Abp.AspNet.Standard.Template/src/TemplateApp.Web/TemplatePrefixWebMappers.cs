using Riok.Mapperly.Abstractions;
using TemplateApp.Authors;
using TemplateApp.Books;
using Volo.Abp.Mapperly;

namespace TemplateApp;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class TemplatePrefixWebMappers : MapperBase<BookDto, CreateUpdateBookDto>
{
    public override partial CreateUpdateBookDto Map(BookDto source);
    public override partial void Map(BookDto source, CreateUpdateBookDto destination);
}

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class TemplatePrefixAuthorDtoToCreateUpdateAuthorDtoMapper : MapperBase<AuthorDto, CreateUpdateAuthorDto>
{
    public override partial CreateUpdateAuthorDto Map(AuthorDto source);
    public override partial void Map(AuthorDto source, CreateUpdateAuthorDto destination);
}
