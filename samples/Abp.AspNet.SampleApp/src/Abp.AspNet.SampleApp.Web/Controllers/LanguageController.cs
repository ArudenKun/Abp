using System;
using System.Web;
using System.Web.Mvc;

namespace Abp.AspNet.SampleApp.Controllers;

public class LanguageController : Controller
{
    public ActionResult Switch(string culture, string? uiCulture = null, string? returnUrl = null)
    {
        var cultureName = string.IsNullOrWhiteSpace(culture) ? "en" : culture;
        var cookie = new HttpCookie("Abp.Localization.CultureName", cultureName)
        {
            Path = "/",
            HttpOnly = false,
            Expires = DateTime.UtcNow.AddYears(1)
        };
        Response.Cookies.Add(cookie);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl!);
        }

        return RedirectToAction("Index", "Home");
    }
}
