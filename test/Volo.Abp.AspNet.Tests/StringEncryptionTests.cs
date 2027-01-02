using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Volo.Abp.Security.Encryption;
using Xunit;

namespace Volo.Abp.AspNet.Tests;

public class StringEncryptionTests
{
    [Fact]
    public void StringEncryptionService_Should_Resolve_And_Roundtrip()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var service = app.ServiceProvider.GetRequiredService<IStringEncryptionService>();

        var encrypted = service.Encrypt("Hello ABP");
        Assert.NotNull(encrypted);
        Assert.NotEqual("Hello ABP", encrypted);
        Assert.Equal("Hello ABP", service.Decrypt(encrypted));

        Assert.Null(service.Encrypt(null));
        Assert.Null(service.Decrypt(null));
        Assert.Null(service.Decrypt(string.Empty));
    }

    [Fact]
    public void StringEncryptionService_Should_Support_Custom_Passphrase_And_Salt()
    {
        using var app = TestAppHelper.Create();
        app.Initialize();

        var service = app.ServiceProvider.GetRequiredService<IStringEncryptionService>();
        var salt = Encoding.UTF8.GetBytes("TestSalt");

        var encrypted = service.Encrypt("Custom secret", "custom-passphrase", salt);

        Assert.NotNull(encrypted);
        Assert.Equal("Custom secret", service.Decrypt(encrypted, "custom-passphrase", salt));
        Assert.NotEqual(encrypted, service.Encrypt("Custom secret", "custom-passphrase", salt: Encoding.UTF8.GetBytes("OtherSalt")));
    }

    [Fact]
    public void StringEncryptionOptions_Should_Bind_From_Configuration()
    {
        using var app = TestAppHelper.Create(
            settings: new Dictionary<string, string?>
            {
                ["StringEncryption:DefaultPassPhrase"] = "configured-test-passphrase",
                ["StringEncryption:KeySize"] = "128"
            }
        );
        app.Initialize();

        var options = app.ServiceProvider.GetRequiredService<IOptions<AbpStringEncryptionOptions>>().Value;

        Assert.Equal("configured-test-passphrase", options.DefaultPassPhrase);
        Assert.Equal(128, options.Keysize);
    }
}
