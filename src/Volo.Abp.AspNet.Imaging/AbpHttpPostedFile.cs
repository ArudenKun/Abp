using System.IO;
using System.Web;

namespace Volo.Abp.Imaging;

internal sealed class AbpHttpPostedFile : HttpPostedFileBase
{
    private readonly byte[] _content;
    private readonly string _contentType;
    private readonly string _fileName;

    public AbpHttpPostedFile(byte[] content, string? contentType, string? fileName)
    {
        _content = content;
        _contentType = contentType ?? string.Empty;
        _fileName = fileName ?? string.Empty;
    }

    public override int ContentLength => _content.Length;

    public override string ContentType => _contentType;

    public override string FileName => _fileName;

    public override Stream InputStream => new MemoryStream(_content, writable: false);

    public override void SaveAs(string filename)
    {
        using var stream = File.Create(filename);
        stream.Write(_content, 0, _content.Length);
    }
}
