using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Abp.AspNet.SampleApp.Shared;
using Validly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ObjectExtending;

namespace Abp.AspNet.SampleApp.Authors;

public class AuthorDto : ExtensibleEntityDto<Guid>, IHasConcurrencyStamp
{
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; }

    [Display(Name = "Short bio")]
    [DataType(DataType.MultilineText)]
    public string ShortBio { get; set; } = string.Empty;

    public DateTime CreationTime { get; set; }

    public DateTime? LastModificationTime { get; set; }
}

[Validatable]
public partial class CreateUpdateAuthorDto : ExtensibleObject, IHasConcurrencyStamp
{
    [ScaffoldColumn(false)]
    public string ConcurrencyStamp { get; set; } = string.Empty;

    [Required]
    [StringLength(AuthorConsts.MaxNameLength)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; } = DateTime.Today;

    [StringLength(AuthorConsts.MaxShortBioLength)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Short bio")]
    public string ShortBio { get; set; } = string.Empty;
}

public class GetAuthorListDto : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public class AuthorExcelDto
{
    public string Name { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string? ShortBio { get; set; }
}

public class AuthorExcelDownloadDto
{
    public string DownloadToken { get; set; } = string.Empty;
    public string? Sorting { get; set; }
}

public interface IAuthorAppService : Volo.Abp.Application.Services.IApplicationService
{
    Task<PagedResultDto<AuthorDto>> GetListAsync(GetAuthorListDto input);

    Task<AuthorDto> GetAsync(Guid id);

    Task<AuthorDto> CreateAsync(CreateUpdateAuthorDto input);

    Task<AuthorDto> UpdateAsync(Guid id, CreateUpdateAuthorDto input);

    Task DeleteAsync(Guid id);

    Task<byte[]> GetListAsExcelFileAsync(AuthorExcelDownloadDto input);

    Task<DownloadTokenResultDto> GetDownloadTokenAsync();
}
