using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Shared;
using Validly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ObjectExtending;

namespace Abp.AspNet.SampleApp.Books;

public class BookDto : ExtensibleEntityDto<Guid>, IHasConcurrencyStamp
{
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    public Guid AuthorId { get; set; }

    [Display(Name = "Author name")]
    public string AuthorName { get; set; } = string.Empty;

    [Display(Name = "Type")]
    public BookType Type { get; set; }

    [Display(Name = "Publish date")]
    public DateTime PublishDate { get; set; }

    [Display(Name = "Price")]
    public float Price { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

[Validatable]
public partial class CreateUpdateBookDto : ExtensibleObject, IHasConcurrencyStamp
{
    [ScaffoldColumn(false)]
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Required]
    [StringLength(128)]
    [Validly.Extensions.Validators.Strings.MinLength(3)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Author")]
    public Guid AuthorId { get; set; }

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
}

public class GetBookListDto : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public class AuthorLookupDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;
}

public class BookExcelDto
{
    public string Name { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public BookType Type { get; set; }
    public DateTime PublishDate { get; set; }
    public float Price { get; set; }
}

public class BookExcelDownloadDto
{
    public string DownloadToken { get; set; } = string.Empty;
    public string? Sorting { get; set; }
}

public interface IBookAppService : Volo.Abp.Application.Services.IApplicationService
{
    Task<PagedResultDto<BookDto>> GetListAsync(GetBookListDto input);

    Task<BookDto> GetAsync(Guid id);

    Task<BookDto> CreateAsync(CreateUpdateBookDto input);

    Task<BookDto> UpdateAsync(Guid id, CreateUpdateBookDto input);

    Task DeleteAsync(Guid id);

    [RemoteService(IsEnabled = false)]
    Task<ListResultDto<AuthorLookupDto>> GetAuthorLookupAsync();

    Task<byte[]> GetListAsExcelFileAsync(BookExcelDownloadDto input);

    Task<DownloadTokenResultDto> GetDownloadTokenAsync();
}
