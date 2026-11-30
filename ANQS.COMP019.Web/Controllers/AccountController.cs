using ANQS.COMP019.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace ANQS.COMP019.Web.Controllers
{
    public class AccountController : Controller
    {
        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Temporary UI preview redirect (to be wired to ASP.NET Identity later)
            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Temporary UI preview state (to be wired to ASP.NET Identity pending-approval flow later)
            TempData["RegistrationPending"] = $"Account request submitted for {model.FullName} ({model.StudentNumber}). You can sign in once the Class President approves your account.";
            return RedirectToAction("Login");
        }
    }
}