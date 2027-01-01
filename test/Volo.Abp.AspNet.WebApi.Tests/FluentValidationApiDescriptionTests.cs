using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Application.Services;
using Volo.Abp.Http.Modeling;
using Xunit;

namespace Volo.Abp.AspNet.WebApi.Tests;

public class ConstraintTestDto
{
    public string? NotEmptyValue { get; set; }

    public string? NotNullValue { get; set; }

    public string? LengthValue { get; set; }

    public string? RegexValue { get; set; }

    public int? MinMaxValue { get; set; }

    public string? Conditional { get; set; }

    public List<string>? Items { get; set; }
}

public class ConstraintTestDtoValidator : AbstractValidator<ConstraintTestDto>
{
    public ConstraintTestDtoValidator()
    {
        RuleFor(x => x.NotEmptyValue).NotEmpty();
        RuleFor(x => x.NotNullValue).NotNull();
        RuleFor(x => x.LengthValue).Length(2, 10);
        RuleFor(x => x.RegexValue).Matches("^[a-z]+$");
        RuleFor(x => x.MinMaxValue).GreaterThan(0).LessThan(10);
        RuleFor(x => x.Conditional)
            .NotEmpty()
            .When(x => x.LengthValue != null);
        RuleForEach(x => x.Items).NotEmpty();
    }
}

public class ValidationRuleAppService : ApplicationService
{
    public Task<string> ValidateAsync(ConstraintTestDto input)
    {
        return Task.FromResult(input.NotEmptyValue ?? string.Empty);
    }
}

public class FluentValidationApiDescriptionTests
{
    [Fact]
    public async Task ApiDescription_Should_Contribute_FluentValidation_Property_Metadata()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetWebApiTestModule>();
        app.Initialize();

        var provider = app.ServiceProvider.GetRequiredService<IApiDescriptionModelProvider>();
        var model = await provider.CreateApiModelAsync(
            new ApplicationApiDescriptionModelRequestDto { IncludeTypes = true }
        );

        var dtoType = model.Types.Values.Single(x =>
            x.Properties != null &&
            x.Properties.Any(p => p.Name == nameof(ConstraintTestDto.NotEmptyValue))
        );
        var properties = dtoType.Properties!.ToDictionary(p => p.Name);

        Assert.True(properties[nameof(ConstraintTestDto.NotEmptyValue)].IsRequired);
        Assert.True(properties[nameof(ConstraintTestDto.NotNullValue)].IsRequired);

        Assert.Equal(2, properties[nameof(ConstraintTestDto.LengthValue)].MinLength);
        Assert.Equal(10, properties[nameof(ConstraintTestDto.LengthValue)].MaxLength);

        Assert.Equal("^[a-z]+$", properties[nameof(ConstraintTestDto.RegexValue)].Regex);

        var minMax = properties[nameof(ConstraintTestDto.MinMaxValue)];
        Assert.Equal("0", minMax.Minimum);
        Assert.True(minMax.MinimumIsExclusive);
        Assert.Equal("10", minMax.Maximum);
        Assert.True(minMax.MaximumIsExclusive);

        Assert.False(properties[nameof(ConstraintTestDto.Conditional)].IsRequired);
        Assert.False(properties[nameof(ConstraintTestDto.Items)].IsRequired);
    }
}
