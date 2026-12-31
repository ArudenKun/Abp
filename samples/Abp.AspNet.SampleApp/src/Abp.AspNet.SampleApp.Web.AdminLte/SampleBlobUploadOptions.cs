namespace Abp.AspNet.SampleApp;

public class SampleBlobUploadOptions
{
    /// <summary>
    /// Maximum accepted blob upload size. Default: 64 MB.
    /// The Web.config request limits leave additional room for multipart form overhead.
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 64L * 1024 * 1024;
}
