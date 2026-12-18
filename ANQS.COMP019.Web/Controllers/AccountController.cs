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

                case LoginOutcome.Removed:
                    TempData["RemovedWarning"] = true;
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
        public async Task<IActionResult> Register(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.HasClaim("MustChangePassword", bool.TrueString))
                {
                    return RedirectToAction(nameof(ChangePassword));
                }

                return RedirectToAction("Index", "Home");
            }

            SetRegisterReturnContext(returnUrl);

            return View(new RegisterViewModel
            {
                AvailableSubjects = await accountService.GetAvailableSubjectsAsync()
            });
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            var safeReturnUrl = SetRegisterReturnContext(returnUrl);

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
            // Normal PENDING Admin approval remains strictly enforced.
            TempData["PendingFirstName"] = model.FirstName;
            TempData["PendingStudentNumber"] = model.StudentNumber;

            return safeReturnUrl is not null
                ? RedirectToAction(nameof(Login), new { returnUrl = safeReturnUrl })
                : RedirectToAction(nameof(Login));
        }

        private string? SetRegisterReturnContext(string? returnUrl)
        {
            var safeReturnUrl = !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? returnUrl
                : null;

            ViewData["ReturnUrl"] = safeReturnUrl;
            ViewData["IsJoinReturnUrl"] = safeReturnUrl is not null &&
                (safeReturnUrl.StartsWith("/join/", StringComparison.OrdinalIgnoreCase) ||
                 safeReturnUrl.StartsWith("/Courses/Join/", StringComparison.OrdinalIgnoreCase));

            return safeReturnUrl;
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

            var shell = await userShellService.BuildShellAsync(User);
            ViewData["Shell"] = shell;

            var model = new ChangePasswordViewModel();
            PopulatePasswordRequestState(user, shell.IsAdmin, model);
            return View(model);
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
            var shell = await userShellService.BuildShellAsync(User);
            ViewData["Shell"] = shell;
            PopulatePasswordRequestState(user, shell.IsAdmin, model);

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

            TempData["PasswordChanged"] = result.QueuedForApproval
                ? "Password change request submitted. Your current password remains active until the Class President approves it."
                : "Your password has been updated successfully.";

            return RedirectToAction(nameof(ChangePassword));
        }

        // POST: /Account/CancelPasswordChangeRequest
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelPasswordChangeRequest(string? returnTo = null)
        {
            var user = await accountService.GetUserByPrincipalAsync(User);
            if (user is null)
            {
                await accountService.LogoutAsync();
                return RedirectToAction(nameof(Login));
            }

            var result = await accountService.CancelPasswordChangeRequestAsync(user.Id);
            var goSettings = string.Equals(returnTo, "Settings", StringComparison.OrdinalIgnoreCase);

            if (result.Succeeded)
            {
                if (goSettings)
                {
                    TempData["SettingsSuccess"] = "Pending password change request cancelled.";
                    return RedirectToAction("Index", "Settings");
                }

                TempData["PasswordChanged"] = "Pending password change request cancelled.";
                return RedirectToAction(nameof(ChangePassword));
            }

            var error = result.Errors?.FirstOrDefault() ?? "Could not cancel the password change request.";
            if (goSettings)
            {
                TempData["SettingsError"] = error;
                return RedirectToAction("Index", "Settings");
            }

            TempData["PasswordCancelError"] = error;
            return RedirectToAction(nameof(ChangePassword));
        }

        private static void PopulatePasswordRequestState(
            Models.Entities.ApplicationUser user,
            bool isAdmin,
            ChangePasswordViewModel model)
        {
            model.IsForcedReset = user.MustChangePassword;
            model.RequiresAdminApproval = !user.MustChangePassword && !isAdmin;
            model.HasPendingPasswordRequest =
                !string.IsNullOrWhiteSpace(user.PendingPasswordHash) &&
                user.PendingPasswordRequestedAt.HasValue;
            model.PendingPasswordRequestedAtDisplay = user.PendingPasswordRequestedAt is DateTimeOffset requestedUtc
                ? KokuTime.ToManila(requestedUtc.UtcDateTime).ToString("MMM d, yyyy · h:mm tt")
                : null;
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