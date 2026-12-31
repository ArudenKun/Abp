using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

public class HomeController : AbpController
{
    private readonly IBookAppService _bookAppService;

    public HomeController(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService;
    }

    public async Task<ActionResult> Index()
    {
        if (User?.Identity?.IsAuthenticated == true &&
            await IsGrantedAsync(SampleAppPermissions.Books.Default))
        {
            var books = await _bookAppService.GetListAsync(new GetBookListDto
            {
                MaxResultCount = 1
            });

            ViewBag.BookCount = books.TotalCount;
        }
        else
        {
            ViewBag.BookCount = "-";
        }

        return View();
    }
}
