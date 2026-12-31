using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Validly;
using Volo.Abp.Autofac;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.Validly.Tests;

[DependsOn(typeof(AbpValidlyModule), typeof(AbpAutofacModule))]
public class ValidlyTestModule : AbpModule
{
}

[Validatable]
public partial class TestValidlyModel
{
    [global::Validly.Extensions.Validators.Common.Required]
    [global::Validly.Extensions.Validators.Strings.MinLength(3)]
    public string Name { get; set; } = string.Empty;

    [global::Validly.Extensions.Validators.Numbers.Between(1, 10)]
    public int Age { get; set; }
}

public class ValidlyTests
{
    private static IAbpApplicationWithInternalServiceProvider CreateApp()
    {
        var app = AbpApplicationFactory.Create<ValidlyTestModule>(options =>
            options.UseAutofac()
        );
        app.Initialize();
        return app;
    }

    [Fact]
    public async Task Source_Generator_Should_Generate_IValidatable_Validation()
    {
        var model = new TestValidlyModel { Name = "ab", Age = 0 };
        Assert.IsAssignableFrom<IValidatable>(model);

        using var result = await ((IValidatable)model).ValidateAsync(new ServiceCollection().BuildServiceProvider());

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Properties, property => property.PropertyPath == nameof(TestValidlyModel.Name));
        Assert.Contains(result.Properties, property => property.PropertyPath == nameof(TestValidlyModel.Age));
        Assert.Contains(
            result.Properties.SelectMany(property => property.Messages),
            message => message.ResourceKey.Contains("MinLength")
        );
        Assert.Contains(
            result.Properties.SelectMany(property => property.Messages),
            message => message.ResourceKey.Contains("Between")
        );
    }

    [Fact]
    public async Task ObjectValidator_Should_Include_Validly_Generated_Errors()
    {
        using var app = CreateApp();
        var validator = app.ServiceProvider.GetRequiredService<IObjectValidator>();

        var errors = await validator.GetErrorsAsync(
            new TestValidlyModel { Name = "ab", Age = 0 }
        );

        Assert.Contains(
            errors,
            error =>
                error.MemberNames.Contains(nameof(TestValidlyModel.Name)) &&
                error.ErrorMessage.Contains("3")
        );
        Assert.Contains(
            errors,
            error =>
                error.MemberNames.Contains(nameof(TestValidlyModel.Age)) &&
                error.ErrorMessage.Length > 0
        );

        await Assert.ThrowsAsync<AbpValidationException>(() =>
            validator.ValidateAsync(new TestValidlyModel { Name = "ab", Age = 0 })
        );
    }

    [Fact]
    public async Task ObjectValidator_Should_Return_No_Errors_For_Valid_Validly_Model()
    {
        using var app = CreateApp();
        var validator = app.ServiceProvider.GetRequiredService<IObjectValidator>();

        var errors = await validator.GetErrorsAsync(
            new TestValidlyModel { Name = "Valid", Age = 5 }
        );

        Assert.Empty(errors);
    }
}
