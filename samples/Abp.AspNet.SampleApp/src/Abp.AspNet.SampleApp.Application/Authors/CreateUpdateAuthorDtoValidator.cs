using System;
using FluentValidation;

namespace Abp.AspNet.SampleApp.Authors;

public class CreateUpdateAuthorDtoValidator : AbstractValidator<CreateUpdateAuthorDto>
{
    public CreateUpdateAuthorDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(AuthorConsts.MaxNameLength);

        RuleFor(x => x.BirthDate)
            .LessThanOrEqualTo(_ => DateTime.Today)
            .WithMessage("Birth date cannot be in the future.");

        RuleFor(x => x.ShortBio)
            .MaximumLength(AuthorConsts.MaxShortBioLength);
    }
}
