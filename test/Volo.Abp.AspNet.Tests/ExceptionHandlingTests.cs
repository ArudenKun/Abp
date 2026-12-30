using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Owin;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.AspNet.ExceptionHandling;
using Volo.Abp.AspNet.Models;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Volo.Abp.Validation;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class ExceptionHandlingTests
{
    [Fact]
    public void Status_Finder_Should_Map_Standard_Exception_Types()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var finder = app.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var context = OwinTestHelper.CreateContext();

        Assert.Equal(HttpStatusCode.BadRequest, finder.GetStatusCode(context, new AbpValidationException("invalid")));
        Assert.Equal(HttpStatusCode.NotFound, finder.GetStatusCode(context, new EntityNotFoundException("missing")));
        Assert.Equal(HttpStatusCode.Conflict, finder.GetStatusCode(context, new AbpDbConcurrencyException()));
        Assert.Equal(HttpStatusCode.NotImplemented, finder.GetStatusCode(context, new NotImplementedException()));
        Assert.Equal(HttpStatusCode.InternalServerError, finder.GetStatusCode(context, new InvalidOperationException()));
        Assert.Equal(HttpStatusCode.Forbidden, finder.GetStatusCode(context, new BusinessException("code", "message")));
        Assert.Equal(HttpStatusCode.Forbidden, finder.GetStatusCode(context, new UserFriendlyException("friendly")));
    }

    [Fact]
    public void Status_Finder_Should_Return_Unauthorized_Or_Forbidden_For_Authorization_Exception()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var finder = app.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();
        var anonymousContext = OwinTestHelper.CreateContext();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            finder.GetStatusCode(anonymousContext, new AbpAuthorizationException("denied"))
        );

        var authenticatedContext = OwinTestHelper.CreateContext(
            user: new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("name", "alice") }, "TestAuth"))
        );

        Assert.Equal(
            HttpStatusCode.Forbidden,
            finder.GetStatusCode(authenticatedContext, new AbpAuthorizationException("denied"))
        );
    }

    [Fact]
    public void Status_Finder_Should_Map_System_Web_HttpException()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var finder = app.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();

        Assert.Equal(
            HttpStatusCode.NotFound,
            finder.GetStatusCode(OwinTestHelper.CreateContext(), new System.Web.HttpException(404, "missing"))
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            finder.GetStatusCode(OwinTestHelper.CreateContext(), new System.Web.HttpException(403, "denied"))
        );
    }

    [Fact]
    public void Status_Finder_Should_Use_Error_Code_Mapping()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpExceptionHttpStatusCodeOptions>(options =>
            {
                options.Map("APP:TOO_MANY_REQUESTS", (HttpStatusCode)429);
            });
        });
        app.Initialize();

        var finder = app.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();

        Assert.Equal(
            (HttpStatusCode)429,
            finder.GetStatusCode(OwinTestHelper.CreateContext(), new CodedException("APP:TOO_MANY_REQUESTS"))
        );
    }

    [Fact]
    public void Status_Finder_Should_Prefer_IHasHttpStatusCode()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpExceptionHttpStatusCodeOptions>(options =>
            {
                options.Map("APP:CODE", (HttpStatusCode)429);
            });
        });
        app.Initialize();

        var finder = app.ServiceProvider.GetRequiredService<IHttpExceptionStatusCodeFinder>();

        Assert.Equal(
            (HttpStatusCode)418,
            finder.GetStatusCode(OwinTestHelper.CreateContext(), new TeapotException())
        );
    }

    [Fact]
    public void Modern_Converter_Should_Convert_UserFriendly_And_Validation_Exceptions()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<IExceptionToErrorInfoConverter>();

        var friendly = converter.Convert(new UserFriendlyException("Friendly message", "42", "More info"));
        Assert.Equal("42", friendly.Code);
        Assert.Equal("Friendly message", friendly.Message);
        Assert.Equal("More info", friendly.Details);

        var validationException = new AbpValidationException("Invalid input");
        validationException.ValidationErrors.Add(new ValidationResult("Name is required", new[] { "Name" }));
        var validation = converter.Convert(validationException);

        Assert.False(string.IsNullOrWhiteSpace(validation.Message));
        Assert.False(string.IsNullOrWhiteSpace(validation.Details));
        var validationError = Assert.Single(validation.ValidationErrors!);
        Assert.Equal("Name is required", validationError.Message);
        Assert.Equal(new[] { "name" }, validationError.Members);
    }

    [Fact]
    public void Modern_Converter_Should_Hide_Internal_Exception_Details_By_Default()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<IExceptionToErrorInfoConverter>();
        var errorInfo = converter.Convert(new InvalidOperationException("TOP-SECRET"));

        Assert.False(string.IsNullOrWhiteSpace(errorInfo.Message));
        Assert.DoesNotContain("TOP-SECRET", errorInfo.Message!);
        Assert.DoesNotContain("TOP-SECRET", errorInfo.Details ?? string.Empty);
    }

    [Fact]
    public void Legacy_Converter_Should_Map_Modern_ErrorInfo()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<ILegacyErrorInfoConverter>();
        var errorInfo = converter.Convert(new RemoteServiceErrorInfo(
            "Message",
            "Details",
            "123",
            null
        )
        {
            ValidationErrors = new[]
            {
                new RemoteServiceValidationErrorInfo("Invalid", new[] { "name", "email" })
            }
        });

        Assert.Equal(123, errorInfo.Code);
        Assert.Equal("Message", errorInfo.Message);
        Assert.Equal("Details", errorInfo.Details);
        var validationError = Assert.Single(errorInfo.ValidationErrors!);
        Assert.Equal("Invalid", validationError.Message);
        Assert.Equal(new[] { "name", "email" }, validationError.Members);
    }

    [Fact]
    public void Legacy_Converter_Should_Handle_NonNumeric_Code_And_Null_Values()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<ILegacyErrorInfoConverter>();
        var errorInfo = converter.Convert(new RemoteServiceErrorInfo
        {
            Code = "APP:ERROR",
            Message = null,
            Details = null,
            ValidationErrors = null
        });

        Assert.Equal(0, errorInfo.Code);
        Assert.Equal(string.Empty, errorInfo.Message);
        Assert.Null(errorInfo.Details);
        Assert.Null(errorInfo.ValidationErrors);
    }

    [Fact]
    public void Legacy_Converter_Should_Use_Modern_Conversion_Pipeline()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<ILegacyErrorInfoConverter>();

        var friendly = converter.Convert(new UserFriendlyException("Friendly message", "42", "More info"));
        Assert.Equal(42, friendly.Code);
        Assert.Equal("Friendly message", friendly.Message);
        Assert.Equal("More info", friendly.Details);
        Assert.Null(friendly.ValidationErrors);

        var validationException = new AbpValidationException("Invalid input");
        validationException.ValidationErrors.Add(new ValidationResult("Name is required", new[] { "Name" }));
        var validation = converter.Convert(validationException);

        var validationError = Assert.Single(validation.ValidationErrors!);
        Assert.Equal("Name is required", validationError.Message);
        Assert.Equal(new[] { "name" }, validationError.Members);

        var internalError = converter.Convert(new InvalidOperationException("TOP-SECRET"));
        Assert.DoesNotContain("TOP-SECRET", internalError.Message!);
        Assert.DoesNotContain("TOP-SECRET", internalError.Details ?? string.Empty);
    }

    [Fact]
    public void Legacy_Converter_Should_Respect_Sensitive_Details_Option()
    {
        using var app = TestAppHelper.Create(services =>
        {
            services.Configure<AbpExceptionHandlingOptions>(options =>
            {
                options.SendExceptionsDetailsToClients = true;
                options.SendStackTraceToClients = false;
            });
        });
        app.Initialize();

        var converter = app.ServiceProvider.GetRequiredService<ILegacyErrorInfoConverter>();
        var errorInfo = converter.Convert(new InvalidOperationException("TOP-SECRET"));

        Assert.Equal("TOP-SECRET", errorInfo.Message);
        Assert.Contains("InvalidOperationException: TOP-SECRET", errorInfo.Details!);
    }

    private sealed class CodedException : Exception, IHasErrorCode
    {
        public string? Code { get; }

        public CodedException(string code)
            : base("Coded error")
        {
            Code = code;
        }
    }

    private sealed class TeapotException : Exception, IHasHttpStatusCode, IHasErrorCode
    {
        public int HttpStatusCode => 418;

        public string? Code => "APP:CODE";
    }
}
