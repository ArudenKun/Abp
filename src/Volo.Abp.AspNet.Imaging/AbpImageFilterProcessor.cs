using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Volo.Abp.AspNet;

namespace Volo.Abp.Imaging;

internal static class AbpImageFilterProcessor
{
    public static async Task ResizeValueAsync(
        IDictionary<string, object> actionParameters,
        string[] parameterNames,
        IImageResizer imageResizer,
        uint? width,
        uint? height,
        ImageResizeMode mode)
    {
        foreach (var parameter in GetSelectedParameters(actionParameters, parameterNames))
        {
            var resized = await ResizeAsync(parameter.Value, imageResizer, width, height, mode)
                .ConfigureAwait(false);
            if (resized != null)
            {
                actionParameters[parameter.Key] = resized;
            }
        }
    }

    public static async Task CompressValueAsync(
        IDictionary<string, object> actionParameters,
        string[] parameterNames,
        IImageCompressor imageCompressor)
    {
        foreach (var parameter in GetSelectedParameters(actionParameters, parameterNames))
        {
            var compressed = await CompressAsync(parameter.Value, imageCompressor)
                .ConfigureAwait(false);
            if (compressed != null)
            {
                actionParameters[parameter.Key] = compressed;
            }
        }
    }

    private static KeyValuePair<string, object>[] GetSelectedParameters(
        IDictionary<string, object> actionParameters,
        string[] parameterNames)
    {
        return parameterNames.Length > 0
            ? actionParameters.Where(x => parameterNames.Contains(x.Key)).ToArray()
            : actionParameters.ToArray();
    }

    private static async Task<object?> ResizeAsync(
        object? value,
        IImageResizer imageResizer,
        uint? width,
        uint? height,
        ImageResizeMode mode)
    {
        var resizeArgs = new ImageResizeArgs(width, height, mode);

        switch (value)
        {
            case null:
                return null;
            case HttpPostedFileBase file:
                return await ResizeFileAsync(file, imageResizer, resizeArgs).ConfigureAwait(false);
            case Stream stream:
                return await ResizeStreamAsync(stream, imageResizer, resizeArgs).ConfigureAwait(false);
            case byte[] bytes:
                return await ResizeBytesAsync(bytes, imageResizer, resizeArgs).ConfigureAwait(false);
            case IEnumerable<byte> bytes:
                return await ResizeBytesAsync(bytes.ToArray(), imageResizer, resizeArgs)
                    .ConfigureAwait(false);
            default:
                return null;
        }
    }

    private static async Task<object?> CompressAsync(
        object? value,
        IImageCompressor imageCompressor)
    {
        switch (value)
        {
            case null:
                return null;
            case HttpPostedFileBase file:
                return await CompressFileAsync(file, imageCompressor).ConfigureAwait(false);
            case Stream stream:
                return await CompressStreamAsync(stream, imageCompressor).ConfigureAwait(false);
            case byte[] bytes:
                return await CompressBytesAsync(bytes, imageCompressor).ConfigureAwait(false);
            case IEnumerable<byte> bytes:
                return await CompressBytesAsync(bytes.ToArray(), imageCompressor)
                    .ConfigureAwait(false);
            default:
                return null;
        }
    }

    private static async Task<HttpPostedFileBase> ResizeFileAsync(
        HttpPostedFileBase file,
        IImageResizer imageResizer,
        ImageResizeArgs resizeArgs)
    {
        if (!IsImage(file.ContentType))
        {
            return file;
        }

        var result = await imageResizer.ResizeAsync(file.InputStream, resizeArgs, file.ContentType)
            .ConfigureAwait(false);
        if (result.State != ImageProcessState.Done)
        {
            return file;
        }

        return new AbpHttpPostedFile(
            await ReadAllBytesAsync(result.Result).ConfigureAwait(false),
            file.ContentType,
            file.FileName
        );
    }

    private static async Task<HttpPostedFileBase> CompressFileAsync(
        HttpPostedFileBase file,
        IImageCompressor imageCompressor)
    {
        if (!IsImage(file.ContentType))
        {
            return file;
        }

        var result = await imageCompressor.CompressAsync(file.InputStream, file.ContentType)
            .ConfigureAwait(false);
        if (result.State != ImageProcessState.Done)
        {
            return file;
        }

        return new AbpHttpPostedFile(
            await ReadAllBytesAsync(result.Result).ConfigureAwait(false),
            file.ContentType,
            file.FileName
        );
    }

    private static async Task<Stream> ResizeStreamAsync(
        Stream stream,
        IImageResizer imageResizer,
        ImageResizeArgs resizeArgs)
    {
        var result = await imageResizer.ResizeAsync(stream, resizeArgs).ConfigureAwait(false);
        if (result.State != ImageProcessState.Done)
        {
            return stream;
        }

        stream.Dispose();
        return result.Result;
    }

    private static async Task<Stream> CompressStreamAsync(
        Stream stream,
        IImageCompressor imageCompressor)
    {
        var result = await imageCompressor.CompressAsync(stream).ConfigureAwait(false);
        if (result.State != ImageProcessState.Done)
        {
            return stream;
        }

        stream.Dispose();
        return result.Result;
    }

    private static async Task<byte[]> ResizeBytesAsync(
        byte[] bytes,
        IImageResizer imageResizer,
        ImageResizeArgs resizeArgs)
    {
        var result = await imageResizer.ResizeAsync(bytes, resizeArgs).ConfigureAwait(false);
        return result.Result;
    }

    private static async Task<byte[]> CompressBytesAsync(
        byte[] bytes,
        IImageCompressor imageCompressor)
    {
        var result = await imageCompressor.CompressAsync(bytes).ConfigureAwait(false);
        return result.Result;
    }

    private static bool IsImage(string? contentType)
    {
        return !string.IsNullOrEmpty(contentType) &&
               contentType!.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream)
    {
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream).ConfigureAwait(false);
        return memoryStream.ToArray();
    }
}

internal static class AbpImageServiceResolver
{
    public static object GetMvcService(Type serviceType, HttpContextBase? httpContext)
    {
        if (httpContext != null &&
            httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey] is IDictionary<string, object> environment &&
            environment.TryGetValue(AbpAspNetConsts.RequestServicesKey, out var value) &&
            value is IServiceProvider services)
        {
            var service = services.GetService(serviceType);
            if (service != null)
            {
                return service;
            }
        }

        var fallback = System.Web.Mvc.DependencyResolver.Current.GetService(serviceType);
        if (fallback != null)
        {
            return fallback;
        }

        throw new InvalidOperationException(
            $"Unable to resolve '{serviceType.FullName}' for the imaging action filter."
        );
    }

    public static object GetWebApiService(
        Type serviceType,
        System.Web.Http.Controllers.HttpActionContext actionContext)
    {
        var dependencyResolver = actionContext.ControllerContext?.Configuration?.DependencyResolver;
        if (dependencyResolver == null)
        {
            throw new InvalidOperationException(
                $"Unable to resolve '{serviceType.FullName}' for the imaging action filter: " +
                "the Web API HttpConfiguration dependency resolver is not available."
            );
        }

        var service = dependencyResolver.GetService(serviceType);
        if (service != null)
        {
            return service;
        }

        throw new InvalidOperationException(
            $"Unable to resolve '{serviceType.FullName}' for the imaging action filter."
        );
    }
}
