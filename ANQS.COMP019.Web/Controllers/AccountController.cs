using System.Text.RegularExpressions;
using ANQS.COMP019.Web.Data;
using ANQS.COMP019.Web.Models;
using ANQS.COMP019.Web.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ANQS.COMP019.Web.Controllers
{
    public class AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        RoleManager<IdentityRole> roleManager) : Controller
    {
        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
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

            var studentId = model.StudentNumber.Trim().ToUpperInvariant();
            var user = await userManager.Users.FirstOrDefaultAsync(u => u.StudentID == studentId);

            if (user is null)
            {
                TempData["AuthError"] = true;
                return View(model);
            }

            var checkResult = await signInManager.CheckPasswordSignInAsync(
                user,
                model.Password,
                lockoutOnFailure: true);

            if (!checkResult.Succeeded)
            {
                TempData["AuthError"] = true;
                return View(model);
            }

            if (!user.IsApproved ||
                !string.Equals(
                    user.AccountStatus,
                    "ACTIVE",
                    StringComparison.OrdinalIgnoreCase))
            {
                TempData["UnapprovedWarning"] = true;
                return View(model);
            }

            await signInManager.SignInAsync(user, isPersistent: false);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var studentId = model.StudentNumber;
            var exists = await userManager.Users.AnyAsync(u => u.StudentID == studentId);

            if (exists)
            {
                ModelState.AddModelError(
                    nameof(model.StudentNumber),
                    "This Student Number is already registered.");
                return View(model);
            }

            // ASP.NET Identity requires a unique non-empty UserName on creation; default to StudentID until customized later.
            var initialUserName = await userManager.Users.AnyAsync(u => u.UserName == studentId)
                ? $"{studentId}-{Guid.NewGuid():N}"
                : studentId;

            var user = new ApplicationUser
            {
                UserName = initialUserName,
                StudentID = studentId,
                FirstName = model.FirstName,
                LastName = model.LastName,
                AccountStatus = "PENDING"
            };

            var createResult = await userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            if (!await roleManager.RoleExistsAsync(Roles.Student))
            {
                await roleManager.CreateAsync(new IdentityRole(Roles.Student));
            }

            var roleResult = await userManager.AddToRoleAsync(user, Roles.Student);
            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            // Pass registrant info to trigger the Pending Approval pop-up modal on Login.cshtml
            TempData["PendingFirstName"] = model.FirstName;
            TempData["PendingStudentNumber"] = studentId;

            return RedirectToAction(nameof(Login));
        }

        // PREVIEW STUBS (localhost testing only):
        //   Voluntary mode: /Account/ChangePassword
        //   Forced mode:    /Account/ChangePassword?forced=true

        // TODO(Identity): add [Authorize] to both ChangePassword actions once ready to wire.
        // TODO(Identity): set ViewData["Shell"] (UserShell) here so the sidebar shows the real signed-in user.
        [HttpGet]
        public IActionResult ChangePassword(bool forced = false)
        {
            // TODO(Identity): ignore the "forced" query param and derive IsForcedReset from
            //                 the signed-in user's MustChangePassword flag instead.
            return View(new ChangePasswordViewModel { IsForcedReset = forced });
        }

        // TODO(Identity): add [Authorize] once ready to wire.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            // Server-side mirror of the 5 Register rules (client checks are only UX).
            // NOTE: Register and the Identity password options/validator must enforce this exact same rule set.
            // Whitespace does NOT count as a special character, but Identity's RequireNonAlphanumeric accepts it,
            // so mirror this rule in a custom IPasswordValidator<ApplicationUser> when wiring Identity.
            if (!string.IsNullOrEmpty(model.NewPassword) &&
                (!Regex.IsMatch(model.NewPassword, "[A-Z]") ||
                 !Regex.IsMatch(model.NewPassword, "[a-z]") ||
                 !Regex.IsMatch(model.NewPassword, @"\d") ||
                 !Regex.IsMatch(model.NewPassword, @"[^A-Za-z0-9\s]")))
            {
                ModelState.AddModelError(nameof(model.NewPassword),
                    "Password must include an uppercase letter, a lowercase letter, a number, and a special character.");
            }

            if (!string.IsNullOrEmpty(model.NewPassword) && model.NewPassword == model.CurrentPassword)
            {
                ModelState.AddModelError(nameof(model.NewPassword),
                    "New password must be different from your current one.");
            }

            if (!ModelState.IsValid)
            {
                return View(model); // password fields are intentionally not repopulated
            }

            // TODO(Identity): var user = await userManager.GetUserAsync(User);
            // TODO(Identity): if (user is null) return RedirectToAction(nameof(Login));
            // TODO(Identity): var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            // TODO(Identity): if (!result.Succeeded) { foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description); return View(model); }
            // TODO(Identity): user.MustChangePassword = false; await userManager.UpdateAsync(user);
            // TODO(Identity): await signInManager.RefreshSignInAsync(user);
            // TODO(Identity): decide forced vs voluntary from user.MustChangePassword, not model.IsForcedReset (hidden field is client-controlled).

            if (model.IsForcedReset)
            {
                return RedirectToAction("Index", "Home");
            }

            TempData["PasswordChanged"] = "Your password has been updated successfully.";
            return RedirectToAction(nameof(ChangePassword));
        }

        // POST: /Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await signInManager.SignOutAsync();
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