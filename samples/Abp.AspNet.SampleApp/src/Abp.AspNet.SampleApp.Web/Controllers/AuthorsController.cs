using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

[AbpMvcAuthorize(SampleAppPermissions.Authors.Default)]
public class AuthorsController : AbpController
{
    private readonly IAuthorAppService _authorAppService;

    public AuthorsController(IAuthorAppService authorAppService)
    {
        _authorAppService = authorAppService;
    }

    public virtual ActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public virtual ActionResult CreateModal()
    {
        return PartialView("CreateModal", new CreateUpdateAuthorDto());
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var author = await _authorAppService.GetAsync(id);
        return PartialView("EditModal", author);
    }
}
