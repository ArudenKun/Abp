using System;
using System.ComponentModel.DataAnnotations;
using Validly;
using Volo.Abp.Application.Dtos;

namespace Abp.AspNet.SampleApp.Books;

public class BookDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public BookType Type { get; set; }

    public DateTime PublishDate { get; set; }

    public float Price { get; set; }

    public string AuthorName { get; set; } = string.Empty;
}

[Validatable]
public partial class CreateUpdateBookDto
{
    [Required]
    [StringLength(128)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public BookType Type { get; set; } = BookType.Adventure;

    [Required]
    [DataType(DataType.Date)]
    public DateTime PublishDate { get; set; } = DateTime.Today;

    [Required]
    [Range(0, 10000)]
    public float Price { get; set; }

    [Required]
    [StringLength(64)]
    [Validly.Extensions.Validators.Strings.MinLength(3)]
    public string AuthorName { get; set; } = string.Empty;
}

public class GetBookListDto : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public interface IBookAppService : Volo.Abp.Application.Services.IApplicationService
{
    System.Threading.Tasks.Task<PagedResultDto<BookDto>> GetListAsync(GetBookListDto input);

    System.Threading.Tasks.Task<BookDto> GetAsync(Guid id);

    System.Threading.Tasks.Task<BookDto> CreateAsync(CreateUpdateBookDto input);

    System.Threading.Tasks.Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input);

    System.Threading.Tasks.Task DeleteAsync(Guid id);
}
