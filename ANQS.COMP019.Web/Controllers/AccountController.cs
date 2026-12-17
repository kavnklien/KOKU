using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers
{
    public class AccountController(
        IAccountService accountService,
        IUserShellService userShellService) : Controller
    {
        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.HasClaim("MustChangePassword", bool.TrueString))
                {
                    return RedirectToAction(nameof(ChangePassword));
                }

                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await accountService.LoginAsync(model);

            switch (result.Outcome)
            {
                case LoginOutcome.Success:
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    return RedirectToAction("Index", "Home");

                case LoginOutcome.MustChangePassword:
                    TempData["ForcePasswordChange"] = true;
                    return RedirectToAction(nameof(ChangePassword));

                case LoginOutcome.Unapproved:
                    TempData["UnapprovedWarning"] = true;
                    return View(model);

                case LoginOutcome.LockedOut:
                    ModelState.AddModelError(
                        string.Empty,
                        "Too many failed login attempts. Please try again in 5 minutes.");
                    TempData["AuthError"] = true;
                    return View(model);

                default:
                    TempData["AuthError"] = true;
                    return View(model);
            }
        }

        // GET: /Account/Register
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.HasClaim("MustChangePassword", bool.TrueString))
                {
                    return RedirectToAction(nameof(ChangePassword));
                }

                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel
            {
                AvailableSubjects = await accountService.GetAvailableSubjectsAsync()
            });
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableSubjects = await accountService.GetAvailableSubjectsAsync();
                return View(model);
            }

            var result = await accountService.RegisterAsync(model);
            if (!result.Succeeded)
            {
                var key = result.DuplicateField ?? string.Empty;
                foreach (var error in result.Errors ?? ["Registration could not be completed."])
                {
                    ModelState.AddModelError(key, error);
                }

                model.AvailableSubjects = await accountService.GetAvailableSubjectsAsync();
                return View(model);
            }

            // Pass registrant info to trigger the Pending Approval pop-up modal on Login.cshtml.
            TempData["PendingFirstName"] = model.FirstName;
            TempData["PendingStudentNumber"] = model.StudentNumber;

            return RedirectToAction(nameof(Login));
        }

        // GET: /Account/ChangePassword
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await accountService.GetUserByPrincipalAsync(User);
            if (user is null)
            {
                await accountService.LogoutAsync();
                return RedirectToAction(nameof(Login));
            }

            ViewData["Shell"] = await userShellService.BuildShellAsync(User);
            return View(new ChangePasswordViewModel
            {
                IsForcedReset = user.MustChangePassword
            });
        }

        // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await accountService.GetUserByPrincipalAsync(User);
            if (user is null)
            {
                await accountService.LogoutAsync();
                return RedirectToAction(nameof(Login));
            }

            var wasForced = user.MustChangePassword;
            model.IsForcedReset = wasForced;
            ViewData["Shell"] = await userShellService.BuildShellAsync(User);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await accountService.ChangePasswordAsync(user.Id, model);
            if (!result.Succeeded)
            {
                var key = result.ErrorField ?? string.Empty;
                foreach (var error in result.Errors ?? ["Password could not be updated."])
                {
                    ModelState.AddModelError(key, error);
                }

                return View(model);
            }

            if (wasForced)
            {
                return RedirectToAction("Index", "Home");
            }

            TempData["PasswordChanged"] = "Your password has been updated successfully.";
            return RedirectToAction(nameof(ChangePassword));
        }

        // POST: /Account/Logout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await accountService.LogoutAsync();
            return RedirectToAction(nameof(Login));
        }

        // GET: /Account/AccessDenied
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return StatusCode(StatusCodes.Status403Forbidden, "Access denied.");
            }

            return RedirectToAction(nameof(Login));
        }
    }
}