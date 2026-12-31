using System;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Abp.AspNet.SampleApp.Books;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Authorization;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.BlobStoring;
using Volo.Abp.Validation;

namespace Abp.AspNet.SampleApp.Controllers;

public class BlobPageModel
{
    public long MaxFileSizeBytes { get; set; }

    public long MaxFileSizeMb => MaxFileSizeBytes / (1024 * 1024);
}

[AbpMvcAuthorize(SampleAppPermissions.Books.Default)]
public class BlobController : AbpController
{
    private readonly IBlobContainer<SampleBlobContainer> _blobContainer;
    private readonly SampleBlobUploadOptions _uploadOptions;

    public BlobController(
        IBlobContainer<SampleBlobContainer> blobContainer,
        IOptions<SampleBlobUploadOptions> uploadOptions
    )
    {
        _blobContainer = blobContainer;
        _uploadOptions = uploadOptions.Value;
    }

    [HttpGet]
    public virtual ActionResult Index()
    {
        return View(
            new BlobPageModel
            {
                MaxFileSizeBytes = _uploadOptions.MaxFileSizeBytes
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [DisableValidation]
    public virtual async Task<ActionResult> Upload(HttpPostedFileBase? file, string? blobName)
    {
        if (file == null || file.ContentLength == 0)
        {
            TempData["ErrorMessage"] = "Please select a non-empty file to upload.";
            return RedirectToAction(nameof(Index));
        }

        if (file.ContentLength > _uploadOptions.MaxFileSizeBytes)
        {
            var maxSizeMb = _uploadOptions.MaxFileSizeBytes / (1024 * 1024);
            TempData["ErrorMessage"] =
                $"File is too large. Maximum allowed size is {maxSizeMb} MB.";
            return RedirectToAction(nameof(Index));
        }

        var name = string.IsNullOrWhiteSpace(blobName)
            ? Path.GetFileName(file.FileName)
            : blobName!.Trim();
        name = Path.GetFileName(name);

        if (string.IsNullOrWhiteSpace(name))
        {
            name = "upload.bin";
        }

        using (var stream = file.InputStream)
        {
            await _blobContainer.SaveAsync(name, stream, overrideExisting: true);
        }

        TempData["SuccessMessage"] = $"Blob '{name}' uploaded to the '{typeof(SampleBlobContainer).Name}' container.";
        TempData["UploadedBlobName"] = name;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public virtual async Task<ActionResult> Download(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return HttpNotFound();
        }

        var bytes = await _blobContainer.GetAllBytesOrNullAsync(name);
        if (bytes == null)
        {
            return HttpNotFound();
        }

        return File(bytes, "application/octet-stream", Path.GetFileName(name));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public virtual async Task<ActionResult> Delete(string name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await _blobContainer.DeleteAsync(name);
            TempData["SuccessMessage"] = $"Blob '{name}' deleted.";
        }

        return RedirectToAction(nameof(Index));
    }
}
