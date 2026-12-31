using System;
using System.ComponentModel.DataAnnotations;
using Validly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.ObjectExtending;

namespace Abp.AspNet.SampleApp.Authors;

public class AuthorDto : ExtensibleEntityDto<Guid>
{
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; }

    [Display(Name = "Short bio")]
    [DataType(DataType.MultilineText)]
    public string ShortBio { get; set; } = string.Empty;
}

[Validatable]
public partial class CreateUpdateAuthorDto : ExtensibleObject
{
    [Required]
    [StringLength(64)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateTime BirthDate { get; set; } = DateTime.Today;

    [StringLength(256)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Short bio")]
    public string ShortBio { get; set; } = string.Empty;
}

public class GetAuthorListDto : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
}

public interface IAuthorAppService : Volo.Abp.Application.Services.IApplicationService
{
    System.Threading.Tasks.Task<PagedResultDto<AuthorDto>> GetListAsync(GetAuthorListDto input);

    System.Threading.Tasks.Task<AuthorDto> GetAsync(Guid id);

    System.Threading.Tasks.Task<AuthorDto> CreateAsync(CreateUpdateAuthorDto input);

    System.Threading.Tasks.Task<AuthorDto> UpdateAsync(Guid id, CreateUpdateAuthorDto input);

    System.Threading.Tasks.Task DeleteAsync(Guid id);
}
