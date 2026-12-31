using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.Expressions;
using Volo.Abp.Identity.Owin;

namespace Abp.AspNet.SampleApp.Controllers;

public class LoginModel
{
    [Required]
    [Display(Name = "User name")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class AccountController : AbpController
{
    private readonly IdentityLogInManager _logInManager;
    private readonly IdentitySignInManager _signInManager;

    public AccountController(
        IdentityLogInManager logInManager,
        IdentitySignInManager signInManager
    )
    {
        _logInManager = logInManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public ActionResult Login(string? returnUrl = null)
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocalOrHome(returnUrl);
        }

        ViewBag.ReturnUrl = returnUrl ?? Url.Action<HomeController>(c => c.Index());
        return View(new LoginModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> Login(LoginModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl ?? Url.Action<HomeController>(c => c.Index());

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var loginResult = await _logInManager.LoginAsync(model.UserName, model.Password);
        if (loginResult.Result != IdentityLoginResultType.Success)
        {
            AddLoginError(loginResult.Result);
            return View(model);
        }

        await _signInManager.SignInWithClaimsAsync(
            loginResult.User!,
            model.RememberMe,
            loginResult.Identity!
        );

        return RedirectToLocalOrHome(returnUrl);
    }

    [HttpGet]
    public ActionResult Logout()
    {
        _signInManager.SignOut();
        return this.RedirectToAction<HomeController>(c => c.Index());
    }

    private void AddLoginError(IdentityLoginResultType result)
    {
        switch (result)
        {
            case IdentityLoginResultType.LockedOut:
                ModelState.AddModelError(
                    string.Empty,
                    "This account is locked out due to repeated failed login attempts. Please try again later."
                );
                break;
            case IdentityLoginResultType.UserIsNotActive:
                ModelState.AddModelError(string.Empty, "This user account is not active.");
                break;
            case IdentityLoginResultType.UserEmailIsNotConfirmed:
                ModelState.AddModelError(string.Empty, "This user's email address is not confirmed.");
                break;
            case IdentityLoginResultType.InvalidPassword:
            case IdentityLoginResultType.InvalidUserNameOrEmailAddress:
            default:
                ModelState.AddModelError(string.Empty, "Invalid user name or password.");
                break;
        }
    }

    private ActionResult RedirectToLocalOrHome(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl!);
        }

        return this.RedirectToAction<HomeController>(c => c.Index());
    }
}
