using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNet.Mvc.Controllers;
using Volo.Abp.AspNet.Mvc.Expressions;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Owin;

namespace TemplateApp.Controllers;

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

public class RegisterModel
{
    [Required]
    [Display(Name = "User name")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Name")]
    public string? Name { get; set; }

    [Display(Name = "Surname")]
    public string? Surname { get; set; }

    [Required]
    [StringLength(128, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [System.ComponentModel.DataAnnotations.Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ForgotPasswordModel
{
    [Required]
    [Display(Name = "User name or email")]
    public string UserNameOrEmail { get; set; } = string.Empty;
}

public class ResetPasswordModel
{
    public Guid UserId { get; set; }

    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [System.ComponentModel.DataAnnotations.Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ResendEmailConfirmationModel
{
    [Required]
    [Display(Name = "User name or email")]
    public string UserNameOrEmail { get; set; } = string.Empty;
}

public class LoginTwoFactorModel
{
    [Required]
    public string Code { get; set; } = string.Empty;
}

public class ProfileModel
{
    [Required]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Surname")]
    public string Surname { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ChangePasswordModel
{
    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 6)]
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [System.ComponentModel.DataAnnotations.Compare(nameof(NewPassword))]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class ManageTwoFactorModel
{
    public bool TwoFactorEnabled { get; set; }

    public string? Email { get; set; }

    public bool EmailConfirmed { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string? CurrentPassword { get; set; }
}

public class AccountController : AbpController
{
    private readonly IdentityLogInManager _logInManager;
    private readonly IdentitySignInManager _signInManager;
    private readonly IdentityAccountManager _accountManager;
    private readonly IdentityUserManager _userManager;
    private readonly IIdentityEmailSender _emailSender;
    private readonly AbpIdentityOptions _identityOptions;

    public AccountController(
        IdentityLogInManager logInManager,
        IdentitySignInManager signInManager,
        IdentityAccountManager accountManager,
        IdentityUserManager userManager,
        IIdentityEmailSender emailSender,
        IOptions<AbpIdentityOptions> identityOptions
    )
    {
        _logInManager = logInManager;
        _signInManager = signInManager;
        _accountManager = accountManager;
        _userManager = userManager;
        _emailSender = emailSender;
        _identityOptions = identityOptions.Value;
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

        if (loginResult.User!.TwoFactorEnabled)
        {
            var code = await _accountManager.GenerateTwoFactorCodeAsync(loginResult.User.Id);
            await _emailSender.SendTwoFactorCodeAsync(loginResult.User, code);
            AbpTwoFactorAuthCookie.Set(
                HttpContext,
                loginResult.User.Id,
                model.RememberMe,
                returnUrl
            );
            return RedirectToAction(nameof(LoginTwoFactor));
        }

        await _signInManager.SignInWithClaimsAsync(
            loginResult.User,
            model.RememberMe,
            loginResult.Identity!
        );

        return RedirectToLocalOrHome(returnUrl);
    }

    [HttpGet]
    public ActionResult LoginTwoFactor()
    {
        if (!AbpTwoFactorAuthCookie.TryGet(HttpContext.Request.Cookies, out _))
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new LoginTwoFactorModel());
    }

    [HttpPost]
    public async Task<ActionResult> LoginTwoFactor(LoginTwoFactorModel model)
    {
        if (!AbpTwoFactorAuthCookie.TryGet(HttpContext.Request.Cookies, out var state))
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var verified = await _accountManager.VerifyTwoFactorCodeAsync(state.UserId, model.Code);
        if (!verified)
        {
            ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:InvalidVerificationCode"));
            return View(model);
        }

        var user = await _accountManager.FindByIdAsync(state.UserId);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:UserNotAvailable"));
            return View(model);
        }

        var identity = await _userManager.CreateIdentityAsync(
            user,
            DefaultAuthenticationTypes.ApplicationCookie
        );
        await _signInManager.SignInWithClaimsAsync(user, state.RememberMe, identity);
        AbpTwoFactorAuthCookie.Clear(HttpContext);
        return RedirectToLocalOrHome(state.ReturnUrl);
    }

    [HttpGet]
    public ActionResult Register()
    {
        if (!_identityOptions.IsSelfRegistrationEnabled)
        {
            return HttpNotFound();
        }

        return View(new RegisterModel());
    }

    [HttpPost]
    public async Task<ActionResult> Register(RegisterModel model)
    {
        if (!_identityOptions.IsSelfRegistrationEnabled)
        {
            return HttpNotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountManager.RegisterAsync(
            model.UserName,
            model.Email,
            model.Password,
            model.Name,
            model.Surname
        );
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        var user = await _accountManager.FindByNameOrEmailAsync(model.UserName);
        if (user != null)
        {
            await SendConfirmationEmailAsync(user);
        }

        TempData["SuccessMessage"] =
            TemplatePrefixLocalizer.L("Account:RegistrationSuccess");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public ActionResult ConfirmEmail(Guid userId, string token)
    {
        ViewBag.UserId = userId;
        ViewBag.Token = token;
        return View();
    }

    [HttpPost]
    [ActionName("ConfirmEmail")]
    public async Task<ActionResult> ConfirmEmailPost(Guid userId, string token)
    {
        var result = await _accountManager.ConfirmEmailAsync(userId, token);
        if (!result.Succeeded)
        {
            ViewBag.Error = string.Join(" ", result.Errors ?? Array.Empty<string>());
            ViewBag.UserId = userId;
            ViewBag.Token = token;
            return View();
        }

        TempData["SuccessMessage"] = TemplatePrefixLocalizer.L("Account:EmailConfirmedSuccess");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public ActionResult ForgotPassword()
    {
        return View(new ForgotPasswordModel());
    }

    [HttpPost]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _accountManager.FindByNameOrEmailAsync(model.UserNameOrEmail);
        if (user != null && user.IsActive && !string.IsNullOrWhiteSpace(user.Email))
        {
            var token = await _accountManager.GeneratePasswordResetTokenAsync(user.Id);
            var callbackUrl = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { userId = user.Id, token },
                Request.Url?.Scheme ?? "http"
            );
            if (!string.IsNullOrWhiteSpace(callbackUrl))
            {
                await _emailSender.SendPasswordResetLinkAsync(user, callbackUrl!);
            }
        }

        TempData["SuccessMessage"] =
            TemplatePrefixLocalizer.L("Account:PasswordResetEmailSent");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public ActionResult ResetPassword(Guid userId, string token)
    {
        return View(new ResetPasswordModel { UserId = userId, Token = token });
    }

    [HttpPost]
    public async Task<ActionResult> ResetPassword(ResetPasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountManager.ResetPasswordAsync(
            model.UserId,
            model.Token,
            model.Password
        );
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        TempData["SuccessMessage"] =
            TemplatePrefixLocalizer.L("Account:PasswordResetSuccess");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public ActionResult ResendEmailConfirmation()
    {
        return View(new ResendEmailConfirmationModel());
    }

    [HttpPost]
    public async Task<ActionResult> ResendEmailConfirmation(ResendEmailConfirmationModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _accountManager.FindByNameOrEmailAsync(model.UserNameOrEmail);
        if (user != null && !user.EmailConfirmed && !string.IsNullOrWhiteSpace(user.Email))
        {
            await SendConfirmationEmailAsync(user);
        }

        TempData["SuccessMessage"] =
            TemplatePrefixLocalizer.L("Account:ConfirmationEmailSent");
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public async Task<ActionResult> ManageProfile()
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(
            "Profile",
            new ProfileModel
            {
                Name = user.Name,
                Surname = user.Surname,
                Email = user.Email
            }
        );
    }

    [HttpPost]
    public async Task<ActionResult> ManageProfile(ProfileModel model)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View("Profile", model);
        }

        var result = await _accountManager.UpdateProfileAsync(
            user.Id,
            model.Name,
            model.Surname,
            model.Email
        );
        if (!result.Result.Succeeded)
        {
            AddErrors(result.Result);
            return View(model);
        }

        if (result.EmailChanged && result.EmailConfirmationToken != null && result.User != null)
        {
            var callbackUrl = Url.Action(
                nameof(ConfirmEmail),
                "Account",
                new { userId = result.User.Id, token = result.EmailConfirmationToken },
                Request.Url?.Scheme ?? "http"
            );
            if (!string.IsNullOrWhiteSpace(callbackUrl))
            {
                await _emailSender.SendEmailConfirmationLinkAsync(result.User, callbackUrl!);
            }
        }

        TempData["SuccessMessage"] = result.EmailChanged
            ? TemplatePrefixLocalizer.L("Account:ProfileUpdatedWithEmail")
            : TemplatePrefixLocalizer.L("Account:ProfileUpdated");
        return RedirectToAction(nameof(ManageProfile));
    }

    [HttpGet]
    public async Task<ActionResult> ChangePassword()
    {
        if (await GetCurrentUserAsync() == null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new ChangePasswordModel());
    }

    [HttpPost]
    public async Task<ActionResult> ChangePassword(ChangePasswordModel model)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _accountManager.ChangePasswordAsync(
            user.Id,
            model.CurrentPassword,
            model.NewPassword
        );
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        var refreshedUser = await _accountManager.FindByIdAsync(user.Id);
        if (refreshedUser != null)
        {
            var identity = await _userManager.CreateIdentityAsync(
                refreshedUser,
                DefaultAuthenticationTypes.ApplicationCookie
            );
            await _signInManager.SignInWithClaimsAsync(refreshedUser, false, identity);
        }

        TempData["SuccessMessage"] = TemplatePrefixLocalizer.L("Account:PasswordChanged");
        return RedirectToAction(nameof(ChangePassword));
    }

    [HttpGet]
    public async Task<ActionResult> ManageTwoFactor()
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(
            new ManageTwoFactorModel
            {
                TwoFactorEnabled = user.TwoFactorEnabled,
                Email = user.Email,
                EmailConfirmed = user.EmailConfirmed
            }
        );
    }

    [HttpPost]
    public async Task<ActionResult> EnableTwoFactor(ManageTwoFactorModel model)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrWhiteSpace(model.CurrentPassword) ||
            !await _userManager.CheckPasswordAsync(user, model.CurrentPassword))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), TemplatePrefixLocalizer.L("Account:CurrentPasswordIncorrect"));
            return await ManageTwoFactorViewAsync(user, model);
        }

        if (!user.EmailConfirmed)
        {
            ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:ConfirmEmailBeforeTwoFactor"));
            return await ManageTwoFactorViewAsync(user, model);
        }

        var result = await _accountManager.SetTwoFactorEnabledAsync(user.Id, true);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return await ManageTwoFactorViewAsync(user, model);
        }

        TempData["SuccessMessage"] = TemplatePrefixLocalizer.L("Account:TwoFactorEnabled");
        return RedirectToAction(nameof(ManageTwoFactor));
    }

    [HttpPost]
    public async Task<ActionResult> DisableTwoFactor(ManageTwoFactorModel model)
    {
        var user = await GetCurrentUserAsync();
        if (user == null)
        {
            return RedirectToAction(nameof(Login));
        }

        if (string.IsNullOrWhiteSpace(model.CurrentPassword) ||
            !await _userManager.CheckPasswordAsync(user, model.CurrentPassword))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), TemplatePrefixLocalizer.L("Account:CurrentPasswordIncorrect"));
            return await ManageTwoFactorViewAsync(user, model);
        }

        var result = await _accountManager.SetTwoFactorEnabledAsync(user.Id, false);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return await ManageTwoFactorViewAsync(user, model);
        }

        TempData["SuccessMessage"] = TemplatePrefixLocalizer.L("Account:TwoFactorDisabled");
        return RedirectToAction(nameof(ManageTwoFactor));
    }

    [HttpGet]
    public ActionResult Logout()
    {
        _signInManager.SignOut();
        return this.RedirectToAction<HomeController>(c => c.Index());
    }

    private async Task<ActionResult> ManageTwoFactorViewAsync(IdentityUser user, ManageTwoFactorModel model)
    {
        model.TwoFactorEnabled = user.TwoFactorEnabled;
        model.Email = user.Email;
        model.EmailConfirmed = user.EmailConfirmed;
        return View(nameof(ManageTwoFactor), model);
    }

    private async Task<IdentityUser?> GetCurrentUserAsync()
    {
        if (User?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userId = User.Identity.GetUserId();
        return Guid.TryParse(userId, out var id)
            ? await _accountManager.FindByIdAsync(id)
            : null;
    }

    private async Task SendConfirmationEmailAsync(IdentityUser user)
    {
        var token = await _accountManager.GenerateEmailConfirmationTokenAsync(user.Id);
        var callbackUrl = Url.Action(
            nameof(ConfirmEmail),
            "Account",
            new { userId = user.Id, token },
            Request.Url?.Scheme ?? "http"
        );
        if (!string.IsNullOrWhiteSpace(callbackUrl))
        {
            await _emailSender.SendEmailConfirmationLinkAsync(user, callbackUrl!);
        }
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors ?? Array.Empty<string>())
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private void AddLoginError(IdentityLoginResultType result)
    {
        switch (result)
        {
            case IdentityLoginResultType.LockedOut:
                ModelState.AddModelError(
                    string.Empty,
                    TemplatePrefixLocalizer.L("Account:LockedOut")
                );
                break;
            case IdentityLoginResultType.UserIsNotActive:
                ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:UserNotActive"));
                break;
            case IdentityLoginResultType.UserEmailIsNotConfirmed:
                ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:EmailNotConfirmed"));
                break;
            case IdentityLoginResultType.InvalidPassword:
            case IdentityLoginResultType.InvalidUserNameOrEmailAddress:
            default:
                ModelState.AddModelError(string.Empty, TemplatePrefixLocalizer.L("Account:InvalidCredentials"));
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
