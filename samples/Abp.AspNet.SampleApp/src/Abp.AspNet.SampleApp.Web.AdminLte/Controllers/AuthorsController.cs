using System;
using System.Net;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Abp.AspNet.SampleApp.Models;
using Volo.Abp.AspNetCore.Mvc;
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> CreateModal(CreateUpdateAuthorDto input)
    {
        await _authorAppService.CreateAsync(input);
        return new HttpStatusCodeResult(HttpStatusCode.NoContent);
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var author = await _authorAppService.GetAsync(id);
        var model = new EditAuthorModalModel
        {
            Id = author.Id,
            Author = new CreateUpdateAuthorDto
            {
                Name = author.Name,
                BirthDate = author.BirthDate,
                ShortBio = author.ShortBio
            }
        };
        foreach (var item in author.ExtraProperties)
        {
            model.Author.ExtraProperties[item.Key] = item.Value;
        }

        return PartialView("EditModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> EditModal(Guid id, CreateUpdateAuthorDto input)
    {
        await _authorAppService.UpdateAsync(id, input);
        return new HttpStatusCodeResult(HttpStatusCode.NoContent);
    }
}
