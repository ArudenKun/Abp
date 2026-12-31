using System;
using FluentValidation;

namespace Abp.AspNet.SampleApp.Books;

public class CreateUpdateBookDtoValidator : AbstractValidator<CreateUpdateBookDto>
{
    public CreateUpdateBookDtoValidator()
    {
        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("Price must be greater than 0.");

        RuleFor(x => x.PublishDate)
            .LessThanOrEqualTo(_ => DateTime.Today)
            .WithMessage("Publish date cannot be in the future.");

        RuleFor(x => x.AuthorId)
            .NotEmpty()
            .WithMessage("Author is required.");
    }
}
