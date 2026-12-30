using System;
using System.Web;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Controllers;

namespace Abp.AspNet.SampleApp.Controllers;

public class LoginModel
{
    public string UserName { get; set; } = "admin";

    public string Password { get; set; } = "1q2w3E*";
}

public class AccountController : AbpController
{
    public const string AuthCookieName = "SampleApp.UserName";

    [HttpGet]
    public ActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl ?? Url.Action("Index", "Home");
        return View(new LoginModel());
    }

    [HttpPost]
    public ActionResult Login(LoginModel model, string? returnUrl = null)
    {
        if (string.IsNullOrWhiteSpace(model.UserName))
        {
            ModelState.AddModelError(nameof(model.UserName), "User name is required.");
            ViewBag.ReturnUrl = returnUrl ?? Url.Action("Index", "Home");
            return View(model);
        }

        var cookie = new HttpCookie(AuthCookieName, model.UserName)
        {
            Path = "/",
            HttpOnly = true
        };
        Response.Cookies.Add(cookie);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl!);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public ActionResult Logout()
    {
        if (Request.Cookies[AuthCookieName] != null)
        {
            var expired = new HttpCookie(AuthCookieName, string.Empty)
            {
                Path = "/",
                Expires = DateTime.UtcNow.AddDays(-1)
            };
            Response.Cookies.Add(expired);
        }

        return RedirectToAction("Index", "Home");
    }
}
