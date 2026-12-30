using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

public class BooksController : AbpController
{
    private readonly IBookAppService _bookAppService;

    public BooksController(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService;
    }

    public async Task<ActionResult> Index()
    {
        var result = await _bookAppService.GetListAsync(new GetBookListDto
        {
            MaxResultCount = 1000,
            Sorting = "Name"
        });

        return View(result.Items);
    }

    [HttpGet]
    public virtual ActionResult CreateModal()
    {
        return PartialView("CreateModal");
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var book = await _bookAppService.GetAsync(id);
        return PartialView("EditModal", book);
    }
}
