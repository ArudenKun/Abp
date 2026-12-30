using Volo.Abp.AspNet.MultiTenancy;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class DomainTenantFormatMatcherTests
{
    [Theory]
    [InlineData("{0}.example.com", "acme.example.com", "acme")]
    [InlineData("{TENANT}.example.com", "acme.example.com", "acme")]
    [InlineData("{0}.example.com", "ACME.Example.COM", "ACME")]
    [InlineData("{0}.example.com;{0}.example.org", "acme.example.org", "acme")]
    [InlineData("http://{0}.example.com:8080/", "acme.example.com", "acme")]
    [InlineData("https://{0}.example.com/", "acme.example.com", "acme")]
    [InlineData("{0}.example.com", "a.b.example.com", "a.b")]
    public void Should_Extract_Tenant_Name(string format, string host, string expected)
    {
        Assert.Equal(expected, DomainTenantFormatMatcher.TryExtractTenantName(format, host));
    }

    [Theory]
    [InlineData("{0}.example.com", "www.example.com")]
    [InlineData("{0}.example.com", "example.com")]
    [InlineData("{0}.example.com", "acme.example.org")]
    [InlineData("{0}.example.com", null)]
    [InlineData(null, "acme.example.com")]
    [InlineData("", "acme.example.com")]
    [InlineData("example.com", "example.com")]
    public void Should_Return_Null_When_Format_Does_Not_Match(string? format, string? host)
    {
        Assert.Null(DomainTenantFormatMatcher.TryExtractTenantName(format, host));
    }
}
