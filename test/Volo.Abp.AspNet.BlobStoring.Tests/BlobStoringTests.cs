using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Autofac;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.Modularity;
using Xunit;

namespace Volo.Abp.AspNet.BlobStoring.Tests;

[BlobContainerName("test")]
public class TestBlobContainer
{
}

[BlobContainerName("second")]
public class SecondBlobContainer
{
}

[DependsOn(
    typeof(AbpBlobStoringModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(AbpAutofacModule)
)]
public class BlobStoringTestModule : AbpModule
{
    public static string BasePath { get; set; } = string.Empty;

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.ConfigureAll((name, container) =>
            {
                container.UseFileSystem(fileSystem =>
                {
                    fileSystem.BasePath = BasePath;
                    fileSystem.AppendContainerNameToBasePath = true;
                });
            });
        });
    }
}

public class BlobStoringTests
{
    [Fact]
    public async Task FileSystem_Provider_Should_Save_Get_Exists_And_Delete_Blobs()
    {
        var root = Path.Combine(Path.GetTempPath(), "abp-blob-tests", Guid.NewGuid().ToString("N"));
        BlobStoringTestModule.BasePath = root;

        try
        {
            using var app = AbpApplicationFactory.Create<BlobStoringTestModule>(options =>
                options.UseAutofac()
            );
            app.Initialize();

            var container = app.ServiceProvider.GetRequiredService<IBlobContainer<TestBlobContainer>>();
            var secondContainer = app.ServiceProvider.GetRequiredService<IBlobContainer<SecondBlobContainer>>();
            var payload = Encoding.UTF8.GetBytes("hello blob storing");

            Assert.False(await container.ExistsAsync("hello.txt"));
            await container.SaveAsync("hello.txt", payload);

            Assert.True(await container.ExistsAsync("hello.txt"));
            Assert.Equal(payload, await container.GetAllBytesAsync("hello.txt"));
            Assert.Equal(payload, await container.GetAllBytesOrNullAsync("hello.txt"));

            await secondContainer.SaveAsync("second.txt", Encoding.UTF8.GetBytes("second"));
            Assert.False(await container.ExistsAsync("second.txt"));
            Assert.True(await secondContainer.ExistsAsync("second.txt"));
            Assert.Equal("second", Encoding.UTF8.GetString(await secondContainer.GetAllBytesAsync("second.txt")));

            Assert.True(File.Exists(Path.Combine(root, "host", "test", "hello.txt")));
            Assert.True(File.Exists(Path.Combine(root, "host", "second", "second.txt")));

            Assert.True(await container.DeleteAsync("hello.txt"));
            Assert.False(await container.ExistsAsync("hello.txt"));
            Assert.Null(await container.GetAllBytesOrNullAsync("hello.txt"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
