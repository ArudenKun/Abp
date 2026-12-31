using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using TemplateApp.Books;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace TemplateApp.Controllers;

[AbpMvcAuthorize(TemplatePrefixPermissions.Books.Default)]
public class BooksController : AbpController
{
    private readonly IBookAppService _bookAppService;

    public BooksController(IBookAppService bookAppService)
    {
        _bookAppService = bookAppService;
    }

    public virtual ActionResult Index()
    {
        return View();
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
