using System.ComponentModel.DataAnnotations;

namespace Abp.AspNet.SampleApp.Books;

public enum BookType
{
    [Display(Name = "Uncategorized")]
    Undefined = 0,

    [Display(Name = "Adventure")]
    Adventure = 1,

    [Display(Name = "Biography")]
    Biography = 2,

    [Display(Name = "Dystopia")]
    Dystopia = 3,

    [Display(Name = "Fantastic")]
    Fantastic = 4,

    [Display(Name = "Horror")]
    Horror = 5,

    [Display(Name = "Science")]
    Science = 6,

    [Display(Name = "Science fiction")]
    ScienceFiction = 7,

    [Display(Name = "Poetry")]
    Poetry = 8
}
