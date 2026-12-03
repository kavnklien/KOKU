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

            if (!string.Equals(user.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase))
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
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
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
