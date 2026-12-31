using System;
using System.ComponentModel.DataAnnotations;
using Validly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.ObjectExtending;

namespace Abp.AspNet.SampleApp.Books;

public class BookDto : ExtensibleEntityDto<Guid>
{
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Type")]
    public BookType Type { get; set; }

    [Display(Name = "Publish date")]
    public DateTime PublishDate { get; set; }

    [Display(Name = "Price")]
    public float Price { get; set; }

    public Guid AuthorId { get; set; }

    public string AuthorName { get; set; } = string.Empty;
}

[Validatable]
public partial class CreateUpdateBookDto : ExtensibleObject
{
    [Required]
    [StringLength(128)]
    [Validly.Extensions.Validators.Strings.MinLength(3)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Type")]
    public BookType Type { get; set; } = BookType.Adventure;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Publish date")]
    public DateTime PublishDate { get; set; } = DateTime.Today;

    [Required]
    [Range(0, 10000)]
    [Display(Name = "Price")]
    public float Price { get; set; }

    [Required]
    [Display(Name = "Author")]
    public Guid AuthorId { get; set; }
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
