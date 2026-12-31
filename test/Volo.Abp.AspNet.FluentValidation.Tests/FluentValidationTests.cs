using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.FluentValidation.Tests;

[DependsOn(typeof(AbpFluentValidationModule), typeof(AbpAutofacModule))]
public class FluentValidationTestModule : AbpModule
{
}

public class TestBookDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    public int Price { get; set; }

    public string? Category { get; set; }
}

public class TestBookDtoValidator : AbstractValidator<TestBookDto>
{
    public TestBookDtoValidator()
    {
        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("Price must be greater than 0.");

        RuleFor(x => x.Category)
            .MustAsync(async (category, cancellationToken) =>
            {
                await Task.Yield();
                return !string.Equals(category, "forbidden", System.StringComparison.OrdinalIgnoreCase);
            })
            .When(x => !string.IsNullOrWhiteSpace(x.Category))
            .WithMessage("Category is forbidden.");
    }
}

public class TestValidatedService : IValidationEnabled, ITransientDependency
{
    public virtual string Validate(TestBookDto input)
    {
        return input.Name;
    }
}

public class FluentValidationTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<FluentValidationTestModule>(options =>
            options.UseAutofac()
        );
        app.Initialize();
        return app;
    }

    [Fact]
    public void Should_Register_Validators_Conventionally()
    {
        using var app = CreateApp();

        var validator = app.ServiceProvider.GetService<IValidator<TestBookDto>>();
        var concreteValidator = app.ServiceProvider.GetService<TestBookDtoValidator>();

        Assert.NotNull(validator);
        Assert.NotNull(concreteValidator);
        Assert.IsType<TestBookDtoValidator>(validator);
    }

    [Fact]
    public async Task ObjectValidator_Should_Combine_DataAnnotations_And_FluentValidation_Errors()
    {
        using var app = CreateApp();
        var validator = app.ServiceProvider.GetRequiredService<IObjectValidator>();

        var dto = new TestBookDto
        {
            Name = string.Empty,
            Price = 0
        };

        var errors = await validator.GetErrorsAsync(dto);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(TestBookDto.Price)));
        Assert.Contains(errors, error => error.ErrorMessage == "Price must be greater than 0.");
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(TestBookDto.Name)));

        await Assert.ThrowsAsync<AbpValidationException>(() => validator.ValidateAsync(dto));
    }

    [Fact]
    public async Task Should_Support_Async_FluentValidation_Rules()
    {
        using var app = CreateApp();
        var validator = app.ServiceProvider.GetRequiredService<IObjectValidator>();

        var dto = new TestBookDto
        {
            Name = "Dune",
            Price = 20,
            Category = "forbidden"
        };

        var errors = await validator.GetErrorsAsync(dto);

        Assert.Contains(errors, error => error.ErrorMessage == "Category is forbidden.");
    }

    [Fact]
    public void Validation_Interceptor_Should_Validate_Service_Methods()
    {
        using var app = CreateApp();
        var service = app.ServiceProvider.GetRequiredService<TestValidatedService>();

        var exception = Assert.Throws<AbpValidationException>(() =>
            service.Validate(new TestBookDto { Name = "Dune", Price = 0 })
        );

        Assert.Contains(
            exception.ValidationErrors,
            error => error.ErrorMessage == "Price must be greater than 0."
        );
    }
}
