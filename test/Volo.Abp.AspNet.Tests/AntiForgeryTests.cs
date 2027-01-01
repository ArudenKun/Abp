using System;
using Volo.Abp.AspNet.Security.AntiForgery;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class AntiForgeryTests
{
    [Fact]
    public void Defaults_Should_Match_ABP_Behavior()
    {
        var options = new AbpAntiForgeryOptions();

        Assert.True(options.IsEnabled);
        Assert.True(options.AutoValidate);
        Assert.Equal(".AspNet.ApplicationCookie", options.AuthorizationCookieName);
        Assert.Equal("__RequestVerificationToken", options.ValidationCookieName);
        Assert.Equal("__RequestVerificationToken", options.TokenFormFieldName);
        Assert.Equal("RequestVerificationToken", options.TokenHeaderName);
        Assert.Equal("XSRF-TOKEN", options.TokenCookie.Name);
        Assert.Equal(TimeSpan.FromDays(3650), options.TokenCookie.Expiration);
        Assert.False(options.TokenCookie.HttpOnly);
        Assert.Same(options.IgnoredHttpMethods, options.AutoValidateIgnoredHttpMethods);
        Assert.True(options.AutoValidateFilter(typeof(AntiForgeryTests)));
        Assert.Contains("GET", options.IgnoredHttpMethods);
        Assert.Contains("HEAD", options.IgnoredHttpMethods);
        Assert.Contains("OPTIONS", options.IgnoredHttpMethods);
        Assert.Contains("TRACE", options.IgnoredHttpMethods);
        Assert.DoesNotContain("POST", options.IgnoredHttpMethods);
    }

    [Fact]
    public void Cookie_Aware_Validation_Should_Skip_Non_Browser_Requests()
    {
        var options = new AbpAntiForgeryOptions();

        Assert.False(AbpAntiForgeryTokenValidator.ShouldValidateForCookies(options, false, false));
        Assert.True(AbpAntiForgeryTokenValidator.ShouldValidateForCookies(options, true, false));
        Assert.True(AbpAntiForgeryTokenValidator.ShouldValidateForCookies(options, false, true));
        Assert.True(AbpAntiForgeryTokenValidator.ShouldValidateForCookies(options, true, true));
    }

    [Fact]
    public void Ignored_Http_Methods_Should_Be_Case_Insensitive()
    {
        var options = new AbpAntiForgeryOptions();

        Assert.True(AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(options, "get"));
        Assert.True(AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(options, "HEAD"));
        Assert.False(AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(options, "post"));
        Assert.False(AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(options, "delete"));
        Assert.False(AbpAntiForgeryTokenValidator.IsIgnoredHttpMethod(options, null));
    }

    [Fact]
    public void Header_Token_Should_Use_Last_Non_Empty_Comma_Separated_Value()
    {
        Assert.Null(AbpAntiForgeryTokenValidator.GetHeaderToken(null));
        Assert.Null(AbpAntiForgeryTokenValidator.GetHeaderToken(""));
        Assert.Equal("token", AbpAntiForgeryTokenValidator.GetHeaderToken("token"));
        Assert.Equal("second", AbpAntiForgeryTokenValidator.GetHeaderToken("first, second"));
        Assert.Equal("second", AbpAntiForgeryTokenValidator.GetHeaderToken("first, second, "));
    }

    [Fact]
    public void IsValid_Should_Return_False_For_Missing_Or_Invalid_Tokens()
    {
        Assert.False(AbpAntiForgeryTokenValidator.IsValid(null, "token"));
        Assert.False(AbpAntiForgeryTokenValidator.IsValid("cookie", null));
        Assert.False(AbpAntiForgeryTokenValidator.IsValid("", "token"));
        Assert.False(AbpAntiForgeryTokenValidator.IsValid("cookie", "invalid"));
    }
}
