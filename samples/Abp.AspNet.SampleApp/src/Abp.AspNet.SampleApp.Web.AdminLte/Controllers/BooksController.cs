using System;
using System.Collections.Generic;
using System.Linq;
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

[AbpMvcAuthorize(SampleAppPermissions.Books.Default)]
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
    public virtual async Task<ActionResult> CreateModal()
    {
        var authors = await GetAuthorSelectListAsync();
        ViewBag.AuthorList = authors;
        var model = new CreateUpdateBookDto
        {
            AuthorId = authors.Count > 0 && Guid.TryParse(authors[0].Value, out var firstAuthorId)
                ? firstAuthorId
                : Guid.Empty
        };
        return PartialView("CreateModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> CreateModal(CreateUpdateBookDto input)
    {
        await _bookAppService.CreateAsync(input);
        return new HttpStatusCodeResult(HttpStatusCode.NoContent);
    }

    [HttpGet]
    public virtual async Task<ActionResult> EditModal(Guid id)
    {
        var book = await _bookAppService.GetAsync(id);
        ViewBag.AuthorList = await GetAuthorSelectListAsync();
        var model = new EditBookModalModel
        {
            Id = book.Id,
            Book = new CreateUpdateBookDto
            {
                Name = book.Name,
                AuthorId = book.AuthorId,
                Type = book.Type,
                PublishDate = book.PublishDate,
                Price = book.Price
            }
        };
        foreach (var item in book.ExtraProperties)
        {
            model.Book.ExtraProperties[item.Key] = item.Value;
        }

        return PartialView("EditModal", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> EditModal(Guid id, CreateUpdateBookDto input)
    {
        await _bookAppService.UpdateAsync(id, input);
        return new HttpStatusCodeResult(HttpStatusCode.NoContent);
    }

    private async Task<List<SelectListItem>> GetAuthorSelectListAsync()
    {
        var authors = await _bookAppService.GetAuthorLookupAsync();
        return authors.Items
            .OrderBy(author => author.Name)
            .Select(author => new SelectListItem
            {
                Value = author.Id.ToString(),
                Text = author.Name
            })
            .ToList();
    }
}
