using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Volo.Abp.AspNet;
using Volo.Abp.Imaging;
using Xunit;

namespace Volo.Abp.AspNet.Mvc.Tests;

public class ImagingTests
{
    [Fact]
    public void Resize_Attribute_Should_Resize_Posted_File_And_Filter_Parameters()
    {
        var resizer = new RecordingImageResizer();
        var services = new ServiceCollection()
            .AddSingleton<IImageResizer>(resizer)
            .BuildServiceProvider();

        var file = new TestPostedFile(new byte[] { 1, 2, 3 }, "image/png", "photo.png");
        var otherBytes = new byte[] { 4, 5 };
        var parameters = new Dictionary<string, object>
        {
            ["file"] = file,
            ["other"] = otherBytes
        };

        var attribute = new ResizeImageAttribute(100, 50, "file")
        {
            Mode = ImageResizeMode.Crop
        };

        attribute.OnActionExecuting(CreateMvcContext(services, parameters));

        var call = Assert.Single(resizer.Calls);
        Assert.Equal(100u, call.Width);
        Assert.Equal(50u, call.Height);
        Assert.Equal(ImageResizeMode.Crop, call.Mode);
        Assert.Equal("image/png", call.MimeType);

        var resized = Assert.IsAssignableFrom<HttpPostedFileBase>(parameters["file"]);
        Assert.Equal("photo.png", resized.FileName);
        Assert.Equal("image/png", resized.ContentType);
        Assert.Equal("resized", ReadAllText(resized.InputStream));
        Assert.Same(otherBytes, parameters["other"]);
    }

    [Fact]
    public void Compress_Attribute_Should_Compress_File_Stream_Bytes_And_Enumerable()
    {
        var compressor = new RecordingImageCompressor();
        var services = new ServiceCollection()
            .AddSingleton<IImageCompressor>(compressor)
            .BuildServiceProvider();

        var file = new TestPostedFile(new byte[] { 1 }, "image/jpeg", "photo.jpg");
        var stream = new MemoryStream(new byte[] { 2 });
        var bytes = new byte[] { 3 };
        var enumerable = new List<byte> { 4 };

        var parameters = new Dictionary<string, object>
        {
            ["file"] = file,
            ["stream"] = stream,
            ["bytes"] = bytes,
            ["enumerable"] = enumerable
        };

        var attribute = new CompressImageAttribute();
        attribute.OnActionExecuting(CreateMvcContext(services, parameters));

        Assert.Equal(4, compressor.Calls.Count);
        Assert.Contains(compressor.Calls, call => call.MimeType == "image/jpeg");
        Assert.Equal(3, compressor.Calls.Count(call => call.MimeType == null));

        var compressedFile = Assert.IsAssignableFrom<HttpPostedFileBase>(parameters["file"]);
        Assert.Equal("photo.jpg", compressedFile.FileName);
        Assert.Equal("compressed", ReadAllText(compressedFile.InputStream));

        var compressedStream = Assert.IsType<MemoryStream>(parameters["stream"]);
        Assert.Equal("compressed", ReadAllText(compressedStream));
        Assert.Throws<ObjectDisposedException>(() => _ = stream.Length);

        Assert.Equal(Encoding.UTF8.GetBytes("compressed"), Assert.IsType<byte[]>(parameters["bytes"]));
        Assert.Equal(Encoding.UTF8.GetBytes("compressed"), Assert.IsType<byte[]>(parameters["enumerable"]));
    }

    [Fact]
    public async Task Official_Imaging_Services_Should_Resolve_And_Return_Unsupported_Without_Provider()
    {
        using var app = AbpApplicationFactory.Create<AbpAspNetMvcTestModule>();
        app.Initialize();

        var resizer = app.ServiceProvider.GetRequiredService<IImageResizer>();
        var compressor = app.ServiceProvider.GetRequiredService<IImageCompressor>();
        var bytes = new byte[] { 1, 2, 3 };

        var resized = await resizer.ResizeAsync(bytes, new ImageResizeArgs(10, 10));
        Assert.Equal(ImageProcessState.Unsupported, resized.State);
        Assert.Same(bytes, resized.Result);

        var compressed = await compressor.CompressAsync(bytes);
        Assert.Equal(ImageProcessState.Unsupported, compressed.State);
        Assert.Same(bytes, compressed.Result);
    }

    [Fact]
    public void Image_Attributes_Should_Leave_Non_Image_Files_And_Unsupported_Results_Unchanged()
    {
        var resizer = new RecordingImageResizer();
        var compressor = new RecordingImageCompressor();
        var services = new ServiceCollection()
            .AddSingleton<IImageResizer>(resizer)
            .AddSingleton<IImageCompressor>(compressor)
            .BuildServiceProvider();

        var textFile = new TestPostedFile(new byte[] { 1 }, "text/plain", "note.txt");
        var unsupportedFile = new TestPostedFile(new byte[] { 2 }, "image/png", "photo.png");
        resizer.State = ImageProcessState.Unsupported;

        var resizeParameters = new Dictionary<string, object> { ["file"] = unsupportedFile };
        new ResizeImageAttribute(10, 10).OnActionExecuting(
            CreateMvcContext(services, resizeParameters)
        );

        var compressParameters = new Dictionary<string, object> { ["file"] = textFile };
        new CompressImageAttribute().OnActionExecuting(
            CreateMvcContext(services, compressParameters)
        );

        Assert.Same(unsupportedFile, resizeParameters["file"]);
        Assert.Same(textFile, compressParameters["file"]);
        Assert.Single(resizer.Calls);
        Assert.Empty(compressor.Calls);
    }

    private static ActionExecutingContext CreateMvcContext(
        IServiceProvider services,
        IDictionary<string, object> parameters)
    {
        var owinContext = OwinTestHelper.CreateContext(
            configure: context => context.Set(AbpAspNetConsts.RequestServicesKey, services)
        );
        var httpContext = MvcTestHttpContextFactory.Create(owinContext, out _);
        var controllerContext = new ControllerContext(
            httpContext,
            new RouteData(),
            new TestImagingController()
        );

        return new ActionExecutingContext(
            controllerContext,
            Mock.Of<ActionDescriptor>(),
            parameters
        );
    }

    private static string ReadAllText(Stream stream)
    {
        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            bufferSize: 1024,
            leaveOpen: true
        );
        return reader.ReadToEnd();
    }

    private sealed class TestImagingController : Controller
    {
    }

    private sealed class TestPostedFile : HttpPostedFileBase
    {
        private readonly byte[] _content;

        public TestPostedFile(byte[] content, string contentType, string fileName)
        {
            _content = content;
            ContentType = contentType;
            FileName = fileName;
        }

        public override int ContentLength => _content.Length;

        public override string ContentType { get; }

        public override string FileName { get; }

        public override Stream InputStream => new MemoryStream(_content, writable: false);

        public override void SaveAs(string filename)
        {
            File.WriteAllBytes(filename, _content);
        }
    }

    private sealed class RecordingImageCompressor : IImageCompressor
    {
        public List<ImageCompressCall> Calls { get; } = new();

        public Task<ImageCompressResult<Stream>> CompressAsync(
            Stream stream,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new ImageCompressCall(mimeType));
            var result = new MemoryStream(Encoding.UTF8.GetBytes("compressed"));
            return Task.FromResult(new ImageCompressResult<Stream>(result, ImageProcessState.Done));
        }

        public Task<ImageCompressResult<byte[]>> CompressAsync(
            byte[] bytes,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new ImageCompressCall(mimeType));
            return Task.FromResult(
                new ImageCompressResult<byte[]>(
                    Encoding.UTF8.GetBytes("compressed"),
                    ImageProcessState.Done
                )
            );
        }
    }

    private sealed class RecordingImageResizer : IImageResizer
    {
        public List<ImageResizeCall> Calls { get; } = new();

        public ImageProcessState State { get; set; } = ImageProcessState.Done;

        public Task<ImageResizeResult<Stream>> ResizeAsync(
            Stream stream,
            ImageResizeArgs resizeArgs,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new ImageResizeCall(resizeArgs.Width, resizeArgs.Height, resizeArgs.Mode, mimeType));
            var result = new MemoryStream(Encoding.UTF8.GetBytes("resized"));
            return Task.FromResult(new ImageResizeResult<Stream>(result, State));
        }

        public Task<ImageResizeResult<byte[]>> ResizeAsync(
            byte[] bytes,
            ImageResizeArgs resizeArgs,
            string? mimeType = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new ImageResizeCall(resizeArgs.Width, resizeArgs.Height, resizeArgs.Mode, mimeType));
            return Task.FromResult(
                new ImageResizeResult<byte[]>(Encoding.UTF8.GetBytes("resized"), State)
            );
        }
    }

    private sealed class ImageResizeCall
    {
        public uint? Width { get; }

        public uint? Height { get; }

        public ImageResizeMode Mode { get; }

        public string? MimeType { get; }

        public ImageResizeCall(uint? width, uint? height, ImageResizeMode mode, string? mimeType)
        {
            Width = width;
            Height = height;
            Mode = mode;
            MimeType = mimeType;
        }
    }

    private sealed class ImageCompressCall
    {
        public string? MimeType { get; }

        public ImageCompressCall(string? mimeType)
        {
            MimeType = mimeType;
        }
    }
}
