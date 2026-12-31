using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web.Http;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.WebApi.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

[RoutePrefix("api/app")]
public class ExcelDownloadController : AbpApiController
{
    [HttpGet]
    [Route("book/as-excel-file")]
    [System.Web.Http.AllowAnonymous]
    public async Task<HttpResponseMessage> BookAsExcelFileAsync(string downloadToken, string? sorting = null)
    {
        var service = LazyGetRequiredService<IBookAppService>();
        var content = await service.GetListAsExcelFileAsync(new BookExcelDownloadDto
        {
            DownloadToken = downloadToken,
            Sorting = sorting
        });
        return CreateFileResponse(content, "Books.xlsx");
    }

    [HttpGet]
    [Route("author/as-excel-file")]
    [System.Web.Http.AllowAnonymous]
    public async Task<HttpResponseMessage> AuthorAsExcelFileAsync(string downloadToken, string? sorting = null)
    {
        var service = LazyGetRequiredService<IAuthorAppService>();
        var content = await service.GetListAsExcelFileAsync(new AuthorExcelDownloadDto
        {
            DownloadToken = downloadToken,
            Sorting = sorting
        });
        return CreateFileResponse(content, "Authors.xlsx");
    }

    private static HttpResponseMessage CreateFileResponse(byte[] content, string fileName)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(content)
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
        );
        response.Content.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
        {
            FileName = fileName
        };
        return response;
    }
}
