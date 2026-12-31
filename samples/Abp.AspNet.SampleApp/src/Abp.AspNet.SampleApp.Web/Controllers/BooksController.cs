using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Authors;
using Abp.AspNet.SampleApp.Books;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

[AbpMvcAuthorize(SampleAppPermissions.Books.Default)]
public class BooksController : AbpController
{
    private readonly IBookAppService _bookAppService;
    private readonly IAuthorRepository _authorRepository;

    public BooksController(IBookAppService bookAppService, IAuthorRepository authorRepository)
    {
        _bookAppService = bookAppService;
        _authorRepository = authorRepository;
    }

    public virtual ActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public virtual async Task<ActionResult> CreateModal()
    {
        ViewBag.AuthorList = await GetAuthorSelectListAsync();
        return PartialView("CreateModal", new CreateUpdateBookDto());
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var book = await _bookAppService.GetAsync(id);
        ViewBag.AuthorList = await GetAuthorSelectListAsync();
        return PartialView("EditModal", book);
    }

    private async Task<List<SelectListItem>> GetAuthorSelectListAsync()
    {
        var authors = await _authorRepository.GetListAsync();
        return authors
            .OrderBy(author => author.Name)
            .Select(author => new SelectListItem
            {
                Value = author.Id.ToString(),
                Text = author.Name
            })
            .ToList();
    }
}
